using System.Collections.Generic;
using System.Threading.Tasks;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Services
{
    public interface IMemberService
    {
        Task<IEnumerable<MemberDto>> GetAllMembersAsync();
        Task<MemberDto> GetMemberByIdAsync(int id);
        Task<MemberDto> CreateMemberAsync(CreateMemberDto createMemberDto);
        Task<MemberDto> UpdateMemberAsync(int id, UpdateMemberDto updateMemberDto);
        Task<bool> DeleteMemberAsync(int id);
        Task<IEnumerable<MemberDto>> SearchMembersAsync(string searchTerm);
        Task<bool> IsMemberActiveAsync(int id);
    }
}