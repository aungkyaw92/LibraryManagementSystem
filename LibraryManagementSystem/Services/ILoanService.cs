using System.Collections.Generic;
using System.Threading.Tasks;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Services
{
    public interface ILoanService
    {
        Task<LoanDto> BorrowBookAsync(CreateLoanDto createLoanDto);
        Task<LoanDto> ReturnBookAsync(int loanId);
        Task<IEnumerable<LoanDto>> GetAllLoansAsync();
        Task<LoanDto> GetLoanByIdAsync(int id);
        Task<IEnumerable<LoanDto>> GetActiveLoansByMemberAsync(int memberId);
        Task<IEnumerable<LoanDto>> GetLoanHistoryByMemberAsync(int memberId);
        Task<IEnumerable<LoanDto>> GetOverdueLoansAsync();
        Task<decimal> CalculateLateFeeAsync(int loanId);
    }
}