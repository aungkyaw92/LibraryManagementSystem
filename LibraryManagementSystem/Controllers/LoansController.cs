using Microsoft.AspNetCore.Mvc;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LibraryManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LoansController : ControllerBase
    {
        private readonly ILoanService _loanService;

        public LoansController(ILoanService loanService)
        {
            _loanService = loanService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<LoanDto>), 200)]
        public async Task<ActionResult<IEnumerable<LoanDto>>> GetAllLoans()
        {
            var loans = await _loanService.GetAllLoansAsync();
            return Ok(loans);
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(LoanDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<LoanDto>> GetLoanById(int id)
        {
            var loan = await _loanService.GetLoanByIdAsync(id);
            if (loan == null)
                return NotFound($"Loan with ID {id} not found.");

            return Ok(loan);
        }

        [HttpPost("borrow")]
        [ProducesResponseType(typeof(LoanDto), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<LoanDto>> BorrowBook([FromBody] CreateLoanDto createLoanDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var loan = await _loanService.BorrowBookAsync(createLoanDto);
                return CreatedAtAction(nameof(GetLoanById), new { id = loan.Id }, loan);
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("{id}/return")]
        [ProducesResponseType(typeof(LoanDto), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<LoanDto>> ReturnBook(int id)
        {
            try
            {
                var loan = await _loanService.ReturnBookAsync(id);
                return Ok(loan);
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("member/{memberId}/active")]
        [ProducesResponseType(typeof(IEnumerable<LoanDto>), 200)]
        public async Task<ActionResult<IEnumerable<LoanDto>>> GetActiveLoansByMember(int memberId)
        {
            var loans = await _loanService.GetActiveLoansByMemberAsync(memberId);
            return Ok(loans);
        }

        [HttpGet("member/{memberId}/history")]
        [ProducesResponseType(typeof(IEnumerable<LoanDto>), 200)]
        public async Task<ActionResult<IEnumerable<LoanDto>>> GetLoanHistoryByMember(int memberId)
        {
            var loans = await _loanService.GetLoanHistoryByMemberAsync(memberId);
            return Ok(loans);
        }

        [HttpGet("overdue")]
        [ProducesResponseType(typeof(IEnumerable<LoanDto>), 200)]
        public async Task<ActionResult<IEnumerable<LoanDto>>> GetOverdueLoans()
        {
            var loans = await _loanService.GetOverdueLoansAsync();
            return Ok(loans);
        }

        [HttpGet("{id}/latefee")]
        [ProducesResponseType(typeof(decimal), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<decimal>> CalculateLateFee(int id)
        {
            try
            {
                var lateFee = await _loanService.CalculateLateFeeAsync(id);
                return Ok(lateFee);
            }
            catch (System.InvalidOperationException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}