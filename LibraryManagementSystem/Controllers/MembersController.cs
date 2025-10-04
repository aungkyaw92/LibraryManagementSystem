using Microsoft.AspNetCore.Mvc;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LibraryManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MembersController : ControllerBase
    {
        private readonly IMemberService _memberService;

        public MembersController(IMemberService memberService)
        {
            _memberService = memberService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<MemberDto>), 200)]
        public async Task<ActionResult<IEnumerable<MemberDto>>> GetAllMembers()
        {
            var members = await _memberService.GetAllMembersAsync();
            return Ok(members);
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(MemberDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<MemberDto>> GetMemberById(int id)
        {
            var member = await _memberService.GetMemberByIdAsync(id);
            if (member == null)
                return NotFound($"Member with ID {id} not found.");

            return Ok(member);
        }

        [HttpGet("search")]
        [ProducesResponseType(typeof(IEnumerable<MemberDto>), 200)]
        public async Task<ActionResult<IEnumerable<MemberDto>>> SearchMembers([FromQuery] string query)
        {
            var members = await _memberService.SearchMembersAsync(query);
            return Ok(members);
        }

        [HttpPost]
        [ProducesResponseType(typeof(MemberDto), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<MemberDto>> CreateMember([FromBody] CreateMemberDto createMemberDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var member = await _memberService.CreateMemberAsync(createMemberDto);
                return CreatedAtAction(nameof(GetMemberById), new { id = member.Id }, member);
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id}")]
        [ProducesResponseType(typeof(MemberDto), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<MemberDto>> UpdateMember(int id, [FromBody] UpdateMemberDto updateMemberDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var member = await _memberService.UpdateMemberAsync(id, updateMemberDto);
                if (member == null)
                    return NotFound($"Member with ID {id} not found.");

                return Ok(member);
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> DeleteMember(int id)
        {
            var result = await _memberService.DeleteMemberAsync(id);
            if (!result)
                return NotFound($"Member with ID {id} not found.");

            return NoContent();
        }

        [HttpGet("{id}/active")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> IsMemberActive(int id)
        {
            var isActive = await _memberService.IsMemberActiveAsync(id);
            return Ok(isActive);
        }
    }
}