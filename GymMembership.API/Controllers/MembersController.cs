using GymMembership.API.DTOs.Members;
using GymMembership.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace GymMembership.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MembersController : ControllerBase
    {
        private readonly IMemberService _memberService;

        public MembersController(IMemberService memberService)
        {
            _memberService = memberService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<MemberDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<MemberDto>>> GetAll(
            [FromQuery] string? search = null,
            [FromQuery] string? status = null,
            [FromQuery] string? category = null)
        {
            var members = await _memberService.GetAllAsync(search, status, category);
            return Ok(members);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(MemberDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MemberDto>> GetById(int id)
        {
            var member = await _memberService.GetByIdAsync(id);
            if (member == null)
                return NotFound(new { message = "Member not found." });

            return Ok(member);
        }

        [HttpPost]
        [ProducesResponseType(typeof(MemberDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<MemberDto>> Create([FromBody] CreateMemberDto request)
        {
            MemberDto created;
            try
            {
                created = await _memberService.CreateAsync(request);
            }
            catch (DuplicatePhoneException ex)
            {
                return Conflict(new { message = ex.Message });
            }

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(MemberDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<MemberDto>> Update(int id, [FromBody] UpdateMemberDto request)
        {
            MemberDto? updated;
            try
            {
                updated = await _memberService.UpdateAsync(id, request);
            }
            catch (DuplicatePhoneException ex)
            {
                return Conflict(new { message = ex.Message });
            }

            if (updated == null)
                return NotFound(new { message = "Member not found." });

            return Ok(updated);
        }

        [HttpPost("{id:int}/renew")]
        [ProducesResponseType(typeof(MemberDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MemberDto>> Renew(int id, [FromBody] RenewMemberDto? request = null)
        {
            int months = request?.Months ?? 1;
            var renewed = await _memberService.RenewAsync(id, months);
            if (renewed == null)
                return NotFound(new { message = "Member not found." });

            return Ok(renewed);
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            bool deleted = await _memberService.DeleteAsync(id);
            if (!deleted)
                return NotFound(new { message = "Member not found." });

            return NoContent();
        }
    }
}
