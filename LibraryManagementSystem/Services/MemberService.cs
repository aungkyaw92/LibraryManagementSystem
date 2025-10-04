using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;

namespace LibraryManagementSystem.Services
{
    public class MemberService : IMemberService
    {
        private readonly IRepository<Member> _memberRepository;
        private readonly ILogger<MemberService> _logger;

        public MemberService(IRepository<Member> memberRepository, ILogger<MemberService> logger)
        {
            _memberRepository = memberRepository ?? throw new ArgumentNullException(nameof(memberRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IEnumerable<MemberDto>> GetAllMembersAsync()
        {
            _logger.LogInformation("Retrieving all members from repository");
            try
            {
                var members = await _memberRepository.GetAllAsync();
                _logger.LogInformation("Successfully retrieved {MemberCount} members", members.Count());
                return members.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving all members");
                throw;
            }
        }

        public async Task<MemberDto> GetMemberByIdAsync(int id)
        {
            _logger.LogInformation("Retrieving member with ID: {MemberId}", id);
            try
            {
                var member = await _memberRepository.GetByIdAsync(id);
                if (member == null)
                {
                    _logger.LogWarning("Member with ID {MemberId} not found", id);
                    return null;
                }

                _logger.LogInformation("Successfully retrieved member: {MemberName} (ID: {MemberId})", member.FullName, member.Id);
                return MapToDto(member);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving member with ID: {MemberId}", id);
                throw;
            }
        }

        public async Task<MemberDto> CreateMemberAsync(CreateMemberDto createMemberDto)
        {
            _logger.LogInformation("Attempting to create new member: {FirstName} {LastName}, Email: {Email}",
                createMemberDto.FirstName, createMemberDto.LastName, createMemberDto.Email);
            try
            {
                if (createMemberDto == null)
                {
                    _logger.LogError("CreateMemberDto is null");
                    throw new ArgumentNullException(nameof(createMemberDto));
                }

                // Check for duplicate email
                var existingMembers = await _memberRepository.FindAsync(m => m.Email == createMemberDto.Email);
                if (existingMembers.Any())
                {
                    _logger.LogWarning("Attempted to create member with duplicate email: {Email}. Member creation failed", createMemberDto.Email);
                    throw new InvalidOperationException($"A member with email {createMemberDto.Email} already exists.");
                }

                var member = new Member
                {
                    FirstName = createMemberDto.FirstName,
                    LastName = createMemberDto.LastName,
                    Email = createMemberDto.Email,
                    PhoneNumber = createMemberDto.PhoneNumber,
                    Address = createMemberDto.Address,
                    MembershipType = createMemberDto.MembershipType ?? "Standard",
                    MembershipDate = DateTime.UtcNow,
                    MembershipExpiryDate = DateTime.UtcNow.AddYears(createMemberDto.MembershipDurationYears),
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                };

                var createdMember = await _memberRepository.AddAsync(member);
                _logger.LogInformation("Successfully created member with ID: {MemberId}, Name: '{MemberName}', Email: {Email}, Type: {MembershipType}",
                    createdMember.Id, createdMember.FullName, createdMember.Email, createdMember.MembershipType);

                return MapToDto(createdMember);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Member creation validation failed for email: {Email}", createMemberDto?.Email);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating member: {Email}", createMemberDto?.Email);
                throw;
            }
        }

        public async Task<MemberDto> UpdateMemberAsync(int id, UpdateMemberDto updateMemberDto)
        {
            _logger.LogInformation("Attempting to update member with ID: {MemberId}", id);
            try
            {
                if (updateMemberDto == null)
                {
                    _logger.LogError("UpdateMemberDto is null for member ID: {MemberId}", id);
                    throw new ArgumentNullException(nameof(updateMemberDto));
                }

                var member = await _memberRepository.GetByIdAsync(id);
                if (member == null)
                {
                    _logger.LogWarning("Member with ID {MemberId} not found for update", id);
                    return null;
                }

                var originalName = member.FullName;
                var changesMade = false;

                // Check for email uniqueness if email is being changed
                if (!string.IsNullOrWhiteSpace(updateMemberDto.Email) && updateMemberDto.Email != member.Email)
                {
                    var existingMembers = await _memberRepository.FindAsync(m => m.Email == updateMemberDto.Email);
                    if (existingMembers.Any())
                    {
                        _logger.LogWarning("Attempted to update member {MemberId} with duplicate email: {Email}", id, updateMemberDto.Email);
                        throw new InvalidOperationException($"A member with email {updateMemberDto.Email} already exists.");
                    }
                }

                if (!string.IsNullOrWhiteSpace(updateMemberDto.FirstName))
                {
                    member.FirstName = updateMemberDto.FirstName;
                    changesMade = true;
                }

                if (!string.IsNullOrWhiteSpace(updateMemberDto.LastName))
                {
                    member.LastName = updateMemberDto.LastName;
                    changesMade = true;
                }

                if (!string.IsNullOrWhiteSpace(updateMemberDto.Email))
                {
                    member.Email = updateMemberDto.Email;
                    changesMade = true;
                }

                if (!string.IsNullOrWhiteSpace(updateMemberDto.PhoneNumber))
                {
                    member.PhoneNumber = updateMemberDto.PhoneNumber;
                    changesMade = true;
                }

                if (!string.IsNullOrWhiteSpace(updateMemberDto.Address))
                {
                    member.Address = updateMemberDto.Address;
                    changesMade = true;
                }

                if (!string.IsNullOrWhiteSpace(updateMemberDto.MembershipType))
                {
                    member.MembershipType = updateMemberDto.MembershipType;
                    changesMade = true;
                }

                if (updateMemberDto.IsActive.HasValue)
                {
                    member.IsActive = updateMemberDto.IsActive.Value;
                    changesMade = true;
                }

                if (changesMade)
                {
                    member.UpdatedDate = DateTime.UtcNow;
                    var updatedMember = await _memberRepository.UpdateAsync(member);
                    _logger.LogInformation("Successfully updated member with ID: {MemberId}, Name: '{MemberName}'", id, updatedMember.FullName);
                    return MapToDto(updatedMember);
                }
                else
                {
                    _logger.LogInformation("No changes made to member with ID: {MemberId}", id);
                    return MapToDto(member);
                }
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Member update validation failed for member ID: {MemberId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating member with ID: {MemberId}", id);
                throw;
            }
        }

        public async Task<bool> DeleteMemberAsync(int id)
        {
            _logger.LogInformation("Attempting to delete (soft delete) member with ID: {MemberId}", id);
            try
            {
                var member = await _memberRepository.GetByIdAsync(id);
                if (member == null)
                {
                    _logger.LogWarning("Member with ID {MemberId} not found for deletion", id);
                    return false;
                }

                var memberName = member.FullName;
                member.IsActive = false;
                member.UpdatedDate = DateTime.UtcNow;
                await _memberRepository.UpdateAsync(member);

                _logger.LogInformation("Successfully soft-deleted member with ID: {MemberId}, Name: '{MemberName}'", id, memberName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting member with ID: {MemberId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<MemberDto>> SearchMembersAsync(string searchTerm)
        {
            _logger.LogInformation("Searching members with search term: '{SearchTerm}'", searchTerm);
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    _logger.LogInformation("Empty search term provided, returning all members");
                    return await GetAllMembersAsync();
                }

                var members = await _memberRepository.FindAsync(m =>
                    m.FirstName.Contains(searchTerm) ||
                    m.LastName.Contains(searchTerm) ||
                    m.Email.Contains(searchTerm) ||
                    m.PhoneNumber.Contains(searchTerm));

                _logger.LogInformation("Found {MemberCount} members matching search term: '{SearchTerm}'", members.Count(), searchTerm);
                return members.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while searching members with term: '{SearchTerm}'", searchTerm);
                throw;
            }
        }

        public async Task<bool> IsMemberActiveAsync(int id)
        {
            _logger.LogInformation("Checking if member with ID {MemberId} is active", id);
            try
            {
                var member = await _memberRepository.GetByIdAsync(id);
                if (member == null)
                {
                    _logger.LogWarning("Member with ID {MemberId} not found when checking active status", id);
                    return false;
                }

                var isActive = member.IsActive;
                _logger.LogInformation("Member ID {MemberId} active status: {IsActive}", id, isActive);
                return isActive;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while checking active status for member ID: {MemberId}", id);
                throw;
            }
        }

        private MemberDto MapToDto(Member member)
        {
            return new MemberDto
            {
                Id = member.Id,
                FirstName = member.FirstName,
                LastName = member.LastName,
                FullName = member.FullName,
                Email = member.Email,
                PhoneNumber = member.PhoneNumber,
                Address = member.Address,
                MembershipDate = member.MembershipDate,
                MembershipExpiryDate = member.MembershipExpiryDate,
                IsActive = member.IsActive,
                MembershipType = member.MembershipType,
                CreatedDate = member.CreatedDate,
                UpdatedDate = member.UpdatedDate
            };
        }
    }
}