using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;

namespace LibraryManagementSystem.Services
{
    public class LoanService : ILoanService
    {
        private readonly IRepository<Loan> _loanRepository;
        private readonly IRepository<Book> _bookRepository;
        private readonly IRepository<Member> _memberRepository;
        private readonly IRepository<Library> _libraryRepository;
        private readonly LibraryDbContext _context;
        private readonly ILogger<LoanService> _logger;

        public LoanService(
            IRepository<Loan> loanRepository,
            IRepository<Book> bookRepository,
            IRepository<Member> memberRepository,
            IRepository<Library> libraryRepository,
            LibraryDbContext context,
            ILogger<LoanService> logger)
        {
            _loanRepository = loanRepository ?? throw new ArgumentNullException(nameof(loanRepository));
            _bookRepository = bookRepository ?? throw new ArgumentNullException(nameof(bookRepository));
            _memberRepository = memberRepository ?? throw new ArgumentNullException(nameof(memberRepository));
            _libraryRepository = libraryRepository ?? throw new ArgumentNullException(nameof(libraryRepository));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<LoanDto> BorrowBookAsync(CreateLoanDto createLoanDto)
        {
            _logger.LogInformation("Processing borrow request - BookId: {BookId}, MemberId: {MemberId}",
                createLoanDto.BookId, createLoanDto.MemberId);

            try
            {
                if (createLoanDto == null)
                {
                    _logger.LogError("CreateLoanDto is null");
                    throw new ArgumentNullException(nameof(createLoanDto));
                }

                // Validate book exists and is available
                var book = await _bookRepository.GetByIdAsync(createLoanDto.BookId);
                if (book == null)
                {
                    _logger.LogWarning("Book with ID {BookId} not found for borrow request", createLoanDto.BookId);
                    throw new InvalidOperationException($"Book with ID {createLoanDto.BookId} not found.");
                }

                if (book.AvailableCopies <= 0)
                {
                    _logger.LogWarning("Book '{BookTitle}' (ID: {BookId}) has no available copies. AvailableCopies: {AvailableCopies}",
                        book.Title, book.Id, book.AvailableCopies);
                    throw new InvalidOperationException($"Book '{book.Title}' is currently not available.");
                }

                if (!book.IsActive)
                {
                    _logger.LogWarning("Book '{BookTitle}' (ID: {BookId}) is not active", book.Title, book.Id);
                    throw new InvalidOperationException($"Book '{book.Title}' is not active.");
                }

                // Validate member exists and is active
                var member = await _memberRepository.GetByIdAsync(createLoanDto.MemberId);
                if (member == null)
                {
                    _logger.LogWarning("Member with ID {MemberId} not found for borrow request", createLoanDto.MemberId);
                    throw new InvalidOperationException($"Member with ID {createLoanDto.MemberId} not found.");
                }

                if (!member.IsActive)
                {
                    _logger.LogWarning("Member '{MemberName}' (ID: {MemberId}) is not active", member.FullName, member.Id);
                    throw new InvalidOperationException($"Member '{member.FullName}' is not active.");
                }

                // Check member's borrowing limit
                var activeLoans = await _loanRepository.FindAsync(l =>
                    l.MemberId == createLoanDto.MemberId && !l.IsReturned);

                var library = (await _libraryRepository.GetAllAsync()).FirstOrDefault();
                var maxBooksAllowed = library?.MaxBooksPerMember ?? 5;

                if (activeLoans.Count() >= maxBooksAllowed)
                {
                    _logger.LogWarning("Member '{MemberName}' (ID: {MemberId}) has reached borrowing limit. Active loans: {ActiveLoans}, Limit: {MaxBooks}",
                        member.FullName, member.Id, activeLoans.Count(), maxBooksAllowed);
                    throw new InvalidOperationException($"Member has reached the maximum borrowing limit of {maxBooksAllowed} books.");
                }

                // Create loan
                var loanPeriod = library?.LoanPeriodDays ?? 14;
                var loan = new Loan
                {
                    BookId = createLoanDto.BookId,
                    MemberId = createLoanDto.MemberId,
                    BorrowDate = DateTime.UtcNow,
                    DueDate = DateTime.UtcNow.AddDays(loanPeriod),
                    IsReturned = false,
                    Notes = createLoanDto.Notes,
                    CreatedDate = DateTime.UtcNow
                };

                // Update book availability
                book.AvailableCopies--;
                book.UpdatedDate = DateTime.UtcNow;

                await _bookRepository.UpdateAsync(book);
                var createdLoan = await _loanRepository.AddAsync(loan);

                _logger.LogInformation("Successfully created loan - LoanId: {LoanId}, Book: '{BookTitle}' (ID: {BookId}), Member: '{MemberName}' (ID: {MemberId}), DueDate: {DueDate}",
                    createdLoan.Id, book.Title, book.Id, member.FullName, member.Id, loan.DueDate.ToString("yyyy-MM-dd"));

                return await MapToDtoAsync(createdLoan);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Borrow request validation failed - BookId: {BookId}, MemberId: {MemberId}",
                    createLoanDto.BookId, createLoanDto.MemberId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing borrow request - BookId: {BookId}, MemberId: {MemberId}",
                    createLoanDto.BookId, createLoanDto.MemberId);
                throw;
            }
        }

        public async Task<LoanDto> ReturnBookAsync(int loanId)
        {
            _logger.LogInformation("Processing return request for LoanId: {LoanId}", loanId);

            try
            {
                var loan = await _context.Loans
                    .Include(l => l.Book)
                    .Include(l => l.Member)
                    .FirstOrDefaultAsync(l => l.Id == loanId);

                if (loan == null)
                {
                    _logger.LogWarning("Loan with ID {LoanId} not found for return", loanId);
                    throw new InvalidOperationException($"Loan with ID {loanId} not found.");
                }

                if (loan.IsReturned)
                {
                    _logger.LogWarning("Loan {LoanId} has already been returned on {ReturnDate}", loanId, loan.ReturnDate);
                    throw new InvalidOperationException("This book has already been returned.");
                }

                // Calculate late fee if overdue
                if (loan.IsOverdue)
                {
                    var library = (await _libraryRepository.GetAllAsync()).FirstOrDefault();
                    var lateFeePerDay = library?.LateFeePerDay ?? 0.50m;
                    loan.LateFee = loan.DaysOverdue * lateFeePerDay;
                    _logger.LogWarning("Book returned late - LoanId: {LoanId}, Book: '{BookTitle}', Member: '{MemberName}', DaysOverdue: {DaysOverdue}, LateFee: ${LateFee:F2}",
                        loanId, loan.Book.Title, loan.Member.FullName, loan.DaysOverdue, loan.LateFee);
                }
                else
                {
                    _logger.LogInformation("Book returned on time - LoanId: {LoanId}, Book: '{BookTitle}', Member: '{MemberName}'",
                        loanId, loan.Book.Title, loan.Member.FullName);
                }

                // Mark as returned
                loan.IsReturned = true;
                loan.ReturnDate = DateTime.UtcNow;
                loan.UpdatedDate = DateTime.UtcNow;

                // Update book availability
                var book = await _bookRepository.GetByIdAsync(loan.BookId);
                book.AvailableCopies++;
                book.UpdatedDate = DateTime.UtcNow;

                await _bookRepository.UpdateAsync(book);
                await _loanRepository.UpdateAsync(loan);

                _logger.LogInformation("Successfully processed return - LoanId: {LoanId}, Book: '{BookTitle}' (ID: {BookId}), AvailableCopies now: {AvailableCopies}",
                    loanId, book.Title, book.Id, book.AvailableCopies);

                return await MapToDtoAsync(loan);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Return request validation failed for LoanId: {LoanId}", loanId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing return for LoanId: {LoanId}", loanId);
                throw;
            }
        }

        public async Task<IEnumerable<LoanDto>> GetAllLoansAsync()
        {
            _logger.LogInformation("Retrieving all loans from repository");
            try
            {
                var loans = await _context.Loans
                    .Include(l => l.Book)
                    .Include(l => l.Member)
                    .ToListAsync();

                _logger.LogInformation("Successfully retrieved {LoanCount} loans", loans.Count);

                var loanDtos = new List<LoanDto>();
                foreach (var loan in loans)
                {
                    loanDtos.Add(await MapToDtoAsync(loan));
                }
                return loanDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving all loans");
                throw;
            }
        }

        public async Task<LoanDto> GetLoanByIdAsync(int id)
        {
            _logger.LogInformation("Retrieving loan with ID: {LoanId}", id);
            try
            {
                var loan = await _context.Loans
                    .Include(l => l.Book)
                    .Include(l => l.Member)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (loan == null)
                {
                    _logger.LogWarning("Loan with ID {LoanId} not found", id);
                    return null;
                }

                _logger.LogInformation("Successfully retrieved loan with ID: {LoanId}", id);
                return await MapToDtoAsync(loan);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving loan with ID: {LoanId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<LoanDto>> GetActiveLoansByMemberAsync(int memberId)
        {
            _logger.LogInformation("Retrieving active loans for member ID: {MemberId}", memberId);
            try
            {
                var loans = await _context.Loans
                    .Include(l => l.Book)
                    .Include(l => l.Member)
                    .Where(l => l.MemberId == memberId && !l.IsReturned)
                    .ToListAsync();

                _logger.LogInformation("Found {ActiveLoanCount} active loans for member ID: {MemberId}", loans.Count, memberId);

                var loanDtos = new List<LoanDto>();
                foreach (var loan in loans)
                {
                    loanDtos.Add(await MapToDtoAsync(loan));
                }
                return loanDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving active loans for member ID: {MemberId}", memberId);
                throw;
            }
        }

        public async Task<IEnumerable<LoanDto>> GetLoanHistoryByMemberAsync(int memberId)
        {
            _logger.LogInformation("Retrieving loan history for member ID: {MemberId}", memberId);
            try
            {
                var loans = await _context.Loans
                    .Include(l => l.Book)
                    .Include(l => l.Member)
                    .Where(l => l.MemberId == memberId)
                    .OrderByDescending(l => l.BorrowDate)
                    .ToListAsync();

                _logger.LogInformation("Found {TotalLoanCount} total loans in history for member ID: {MemberId}", loans.Count, memberId);

                var loanDtos = new List<LoanDto>();
                foreach (var loan in loans)
                {
                    loanDtos.Add(await MapToDtoAsync(loan));
                }
                return loanDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving loan history for member ID: {MemberId}", memberId);
                throw;
            }
        }

        public async Task<IEnumerable<LoanDto>> GetOverdueLoansAsync()
        {
            _logger.LogInformation("Retrieving all overdue loans");
            try
            {
                var loans = await _context.Loans
                    .Include(l => l.Book)
                    .Include(l => l.Member)
                    .Where(l => !l.IsReturned && l.DueDate < DateTime.UtcNow)
                    .ToListAsync();

                _logger.LogInformation("Found {OverdueLoanCount} overdue loans", loans.Count);

                if (loans.Any())
                {
                    _logger.LogWarning("There are {OverdueLoanCount} overdue loans requiring attention", loans.Count);
                }

                var loanDtos = new List<LoanDto>();
                foreach (var loan in loans)
                {
                    loanDtos.Add(await MapToDtoAsync(loan));
                }
                return loanDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving overdue loans");
                throw;
            }
        }

        public async Task<decimal> CalculateLateFeeAsync(int loanId)
        {
            _logger.LogInformation("Calculating late fee for loan ID: {LoanId}", loanId);
            try
            {
                var loan = await _loanRepository.GetByIdAsync(loanId);
                if (loan == null)
                {
                    _logger.LogWarning("Loan with ID {LoanId} not found for late fee calculation", loanId);
                    throw new InvalidOperationException($"Loan with ID {loanId} not found.");
                }

                if (!loan.IsOverdue)
                {
                    _logger.LogInformation("Loan ID {LoanId} is not overdue. Late fee: $0.00", loanId);
                    return 0;
                }

                var library = (await _libraryRepository.GetAllAsync()).FirstOrDefault();
                var lateFeePerDay = library?.LateFeePerDay ?? 0.50m;
                var lateFee = loan.DaysOverdue * lateFeePerDay;

                _logger.LogInformation("Calculated late fee for loan ID {LoanId}: ${LateFee:F2} ({DaysOverdue} days × ${LateFeePerDay:F2}/day)",
                    loanId, lateFee, loan.DaysOverdue, lateFeePerDay);

                return lateFee;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Late fee calculation failed for loan ID: {LoanId}", loanId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while calculating late fee for loan ID: {LoanId}", loanId);
                throw;
            }
        }

        private async Task<LoanDto> MapToDtoAsync(Loan loan)
        {
            if (loan.Book == null)
                loan.Book = await _bookRepository.GetByIdAsync(loan.BookId);

            if (loan.Member == null)
                loan.Member = await _memberRepository.GetByIdAsync(loan.MemberId);

            return new LoanDto
            {
                Id = loan.Id,
                BookId = loan.BookId,
                BookTitle = loan.Book?.Title,
                MemberId = loan.MemberId,
                MemberName = loan.Member?.FullName,
                BorrowDate = loan.BorrowDate,
                DueDate = loan.DueDate,
                ReturnDate = loan.ReturnDate,
                IsReturned = loan.IsReturned,
                IsOverdue = loan.IsOverdue,
                DaysOverdue = loan.DaysOverdue,
                LateFee = loan.LateFee,
                Notes = loan.Notes,
                CreatedDate = loan.CreatedDate,
                UpdatedDate = loan.UpdatedDate
            };
        }
    }
}