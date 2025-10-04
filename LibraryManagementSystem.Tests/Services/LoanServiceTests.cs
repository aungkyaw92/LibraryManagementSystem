using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;
using LibraryManagementSystem.Services;

namespace LibraryManagementSystem.Tests.Services
{
    public class LoanServiceTests
    {
        private readonly Mock<IRepository<Loan>> _mockLoanRepository;
        private readonly Mock<IRepository<Book>> _mockBookRepository;
        private readonly Mock<IRepository<Member>> _mockMemberRepository;
        private readonly Mock<IRepository<Library>> _mockLibraryRepository;
        private readonly Mock<LibraryDbContext> _mockContext;
        private readonly Mock<ILogger<LoanService>> _mockLogger;
        private readonly LoanService _loanService;

        public LoanServiceTests()
        {
            _mockLoanRepository = new Mock<IRepository<Loan>>();
            _mockBookRepository = new Mock<IRepository<Book>>();
            _mockMemberRepository = new Mock<IRepository<Member>>();
            _mockLibraryRepository = new Mock<IRepository<Library>>();

            var options = new DbContextOptionsBuilder<LibraryDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _mockContext = new Mock<LibraryDbContext>(options);

            _mockLogger = new Mock<ILogger<LoanService>>();

            _loanService = new LoanService(
                _mockLoanRepository.Object,
                _mockBookRepository.Object,
                _mockMemberRepository.Object,
                _mockLibraryRepository.Object,
                _mockContext.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task BorrowBookAsync_WithValidData_ShouldCreateLoan()
        {
            // Arrange
            var createLoanDto = new CreateLoanDto
            {
                BookId = 1,
                MemberId = 1,
                Notes = "Test loan"
            };

            var book = new Book
            {
                Id = 1,
                Title = "Test Book",
                AvailableCopies = 3,
                TotalCopies = 5,
                IsActive = true
            };

            var member = new Member
            {
                Id = 1,
                FirstName = "John",
                LastName = "Doe",
                IsActive = true
            };

            var library = new Library
            {
                Id = 1,
                MaxBooksPerMember = 5,
                LoanPeriodDays = 14
            };

            _mockBookRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(book);

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(member);

            _mockLibraryRepository.Setup(repo => repo.GetAllAsync())
                .ReturnsAsync(new List<Library> { library });

            _mockLoanRepository.Setup(repo => repo.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Loan, bool>>>()))
                .ReturnsAsync(new List<Loan>());

            _mockBookRepository.Setup(repo => repo.UpdateAsync(It.IsAny<Book>()))
                .ReturnsAsync((Book b) => b);

            _mockLoanRepository.Setup(repo => repo.AddAsync(It.IsAny<Loan>()))
                .ReturnsAsync((Loan l) => { l.Id = 1; return l; });

            // Act
            var result = await _loanService.BorrowBookAsync(createLoanDto);

            // Assert
            result.Should().NotBeNull();
            result.BookId.Should().Be(1);
            result.MemberId.Should().Be(1);
            result.IsReturned.Should().BeFalse();

            _mockBookRepository.Verify(repo => repo.UpdateAsync(It.Is<Book>(b => b.AvailableCopies == 2)), Times.Once);
        }

        [Fact]
        public async Task BorrowBookAsync_WhenBookNotFound_ShouldThrowException()
        {
            // Arrange
            var createLoanDto = new CreateLoanDto
            {
                BookId = 999,
                MemberId = 1
            };

            _mockBookRepository.Setup(repo => repo.GetByIdAsync(999))
                .ReturnsAsync((Book)null);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _loanService.BorrowBookAsync(createLoanDto)
            );
        }

        [Fact]
        public async Task BorrowBookAsync_WhenBookNotAvailable_ShouldThrowException()
        {
            // Arrange
            var createLoanDto = new CreateLoanDto
            {
                BookId = 1,
                MemberId = 1
            };

            var book = new Book
            {
                Id = 1,
                Title = "Test Book",
                AvailableCopies = 0,
                IsActive = true
            };

            _mockBookRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(book);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _loanService.BorrowBookAsync(createLoanDto)
            );
        }

        [Fact]
        public async Task BorrowBookAsync_WhenMemberNotFound_ShouldThrowException()
        {
            // Arrange
            var createLoanDto = new CreateLoanDto
            {
                BookId = 1,
                MemberId = 999
            };

            var book = new Book
            {
                Id = 1,
                AvailableCopies = 3,
                IsActive = true
            };

            _mockBookRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(book);

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(999))
                .ReturnsAsync((Member)null);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _loanService.BorrowBookAsync(createLoanDto)
            );
        }

        [Fact]
        public async Task BorrowBookAsync_WhenMemberReachedLimit_ShouldThrowException()
        {
            // Arrange
            var createLoanDto = new CreateLoanDto
            {
                BookId = 1,
                MemberId = 1
            };

            var book = new Book
            {
                Id = 1,
                AvailableCopies = 3,
                IsActive = true
            };

            var member = new Member
            {
                Id = 1,
                IsActive = true
            };

            var library = new Library
            {
                Id = 1,
                MaxBooksPerMember = 2
            };

            var activeLoans = new List<Loan>
            {
                new Loan { Id = 1, MemberId = 1, IsReturned = false },
                new Loan { Id = 2, MemberId = 1, IsReturned = false }
            };

            _mockBookRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(book);

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(member);

            _mockLibraryRepository.Setup(repo => repo.GetAllAsync())
                .ReturnsAsync(new List<Library> { library });

            _mockLoanRepository.Setup(repo => repo.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Loan, bool>>>()))
                .ReturnsAsync(activeLoans);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _loanService.BorrowBookAsync(createLoanDto)
            );
        }

        [Fact]
        public async Task CalculateLateFeeAsync_WhenLoanNotOverdue_ShouldReturnZero()
        {
            // Arrange
            var loan = new Loan
            {
                Id = 1,
                DueDate = DateTime.UtcNow.AddDays(5),
                IsReturned = false
            };

            _mockLoanRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(loan);

            // Act
            var result = await _loanService.CalculateLateFeeAsync(1);

            // Assert
            result.Should().Be(0);
        }

        [Fact]
        public async Task CalculateLateFeeAsync_WhenLoanOverdue_ShouldCalculateCorrectFee()
        {
            // Arrange
            var loan = new Loan
            {
                Id = 1,
                DueDate = DateTime.UtcNow.AddDays(-5),
                IsReturned = false
            };

            var library = new Library
            {
                Id = 1,
                LateFeePerDay = 0.50m
            };

            _mockLoanRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(loan);

            _mockLibraryRepository.Setup(repo => repo.GetAllAsync())
                .ReturnsAsync(new List<Library> { library });

            // Act
            var result = await _loanService.CalculateLateFeeAsync(1);

            // Assert
            result.Should().BeGreaterThan(0);
            result.Should().Be(loan.DaysOverdue * 0.50m);
        }

        [Fact]
        public async Task CalculateLateFeeAsync_WhenLoanNotFound_ShouldThrowException()
        {
            // Arrange
            _mockLoanRepository.Setup(repo => repo.GetByIdAsync(999))
                .ReturnsAsync((Loan)null);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _loanService.CalculateLateFeeAsync(999)
            );
        }
    }
}