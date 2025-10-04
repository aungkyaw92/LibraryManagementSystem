using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;
using LibraryManagementSystem.Services;

namespace LibraryManagementSystem.Tests.Services
{
    public class MemberServiceTests
    {
        private readonly Mock<IRepository<Member>> _mockMemberRepository;
        private readonly Mock<ILogger<MemberService>> _mockLogger;
        private readonly MemberService _memberService;

        public MemberServiceTests()
        {
            _mockMemberRepository = new Mock<IRepository<Member>>();
            _mockLogger = new Mock<ILogger<MemberService>>();
            _memberService = new MemberService(_mockMemberRepository.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task GetAllMembersAsync_ShouldReturnAllMembers()
        {
            // Arrange
            var members = new List<Member>
            {
                new Member { Id = 1, FirstName = "John", LastName = "Doe", Email = "john@email.com", IsActive = true },
                new Member { Id = 2, FirstName = "Jane", LastName = "Smith", Email = "jane@email.com", IsActive = true }
            };

            _mockMemberRepository.Setup(repo => repo.GetAllAsync())
                .ReturnsAsync(members);

            // Act
            var result = await _memberService.GetAllMembersAsync();

            // Assert
            result.Should().HaveCount(2);
            result.Should().Contain(m => m.FirstName == "John");
            result.Should().Contain(m => m.FirstName == "Jane");
        }

        [Fact]
        public async Task GetMemberByIdAsync_WhenMemberExists_ShouldReturnMember()
        {
            // Arrange
            var member = new Member
            {
                Id = 1,
                FirstName = "John",
                LastName = "Doe",
                Email = "john@email.com",
                PhoneNumber = "555-0101",
                IsActive = true
            };

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(member);

            // Act
            var result = await _memberService.GetMemberByIdAsync(1);

            // Assert
            result.Should().NotBeNull();
            result.FirstName.Should().Be("John");
            result.LastName.Should().Be("Doe");
            result.Email.Should().Be("john@email.com");
            result.FullName.Should().Be("John Doe");
        }

        [Fact]
        public async Task GetMemberByIdAsync_WhenMemberDoesNotExist_ShouldReturnNull()
        {
            // Arrange
            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(999))
                .ReturnsAsync((Member)null);

            // Act
            var result = await _memberService.GetMemberByIdAsync(999);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task CreateMemberAsync_WithValidData_ShouldCreateMember()
        {
            // Arrange
            var createMemberDto = new CreateMemberDto
            {
                FirstName = "Alice",
                LastName = "Johnson",
                Email = "alice@email.com",
                PhoneNumber = "555-0103",
                Address = "123 Main St",
                MembershipType = "Premium",
                MembershipDurationYears = 1
            };

            _mockMemberRepository.Setup(repo => repo.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Member, bool>>>()))
                .ReturnsAsync(new List<Member>());

            _mockMemberRepository.Setup(repo => repo.AddAsync(It.IsAny<Member>()))
                .ReturnsAsync((Member m) => { m.Id = 1; return m; });

            // Act
            var result = await _memberService.CreateMemberAsync(createMemberDto);

            // Assert
            result.Should().NotBeNull();
            result.FirstName.Should().Be("Alice");
            result.LastName.Should().Be("Johnson");
            result.Email.Should().Be("alice@email.com");
            result.MembershipType.Should().Be("Premium");
            result.IsActive.Should().BeTrue();
        }

        [Fact]
        public async Task CreateMemberAsync_WithDuplicateEmail_ShouldThrowException()
        {
            // Arrange
            var createMemberDto = new CreateMemberDto
            {
                FirstName = "Bob",
                LastName = "Wilson",
                Email = "duplicate@email.com"
            };

            var existingMember = new Member { Id = 1, Email = "duplicate@email.com" };

            _mockMemberRepository.Setup(repo => repo.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Member, bool>>>()))
                .ReturnsAsync(new List<Member> { existingMember });

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _memberService.CreateMemberAsync(createMemberDto)
            );
        }

        [Fact]
        public async Task UpdateMemberAsync_WithValidData_ShouldUpdateMember()
        {
            // Arrange
            var existingMember = new Member
            {
                Id = 1,
                FirstName = "John",
                LastName = "Doe",
                Email = "john@email.com",
                IsActive = true
            };

            var updateMemberDto = new UpdateMemberDto
            {
                FirstName = "Jonathan",
                PhoneNumber = "555-9999"
            };

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(existingMember);

            _mockMemberRepository.Setup(repo => repo.UpdateAsync(It.IsAny<Member>()))
                .ReturnsAsync((Member m) => m);

            // Act
            var result = await _memberService.UpdateMemberAsync(1, updateMemberDto);

            // Assert
            result.Should().NotBeNull();
            result.FirstName.Should().Be("Jonathan");
            result.PhoneNumber.Should().Be("555-9999");
        }

        [Fact]
        public async Task UpdateMemberAsync_WhenMemberDoesNotExist_ShouldReturnNull()
        {
            // Arrange
            var updateMemberDto = new UpdateMemberDto { FirstName = "Test" };

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(999))
                .ReturnsAsync((Member)null);

            // Act
            var result = await _memberService.UpdateMemberAsync(999, updateMemberDto);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task UpdateMemberAsync_WithDuplicateEmail_ShouldThrowException()
        {
            // Arrange
            var existingMember = new Member
            {
                Id = 1,
                FirstName = "John",
                Email = "john@email.com"
            };

            var otherMember = new Member
            {
                Id = 2,
                Email = "taken@email.com"
            };

            var updateMemberDto = new UpdateMemberDto
            {
                Email = "taken@email.com"
            };

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(existingMember);

            _mockMemberRepository.Setup(repo => repo.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Member, bool>>>()))
                .ReturnsAsync(new List<Member> { otherMember });

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _memberService.UpdateMemberAsync(1, updateMemberDto)
            );
        }

        [Fact]
        public async Task DeleteMemberAsync_WhenMemberExists_ShouldSoftDeleteMember()
        {
            // Arrange
            var member = new Member
            {
                Id = 1,
                FirstName = "John",
                IsActive = true
            };

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(member);

            _mockMemberRepository.Setup(repo => repo.UpdateAsync(It.IsAny<Member>()))
                .ReturnsAsync((Member m) => m);

            // Act
            var result = await _memberService.DeleteMemberAsync(1);

            // Assert
            result.Should().BeTrue();
            _mockMemberRepository.Verify(repo => repo.UpdateAsync(It.Is<Member>(m => m.IsActive == false)), Times.Once);
        }

        [Fact]
        public async Task DeleteMemberAsync_WhenMemberDoesNotExist_ShouldReturnFalse()
        {
            // Arrange
            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(999))
                .ReturnsAsync((Member)null);

            // Act
            var result = await _memberService.DeleteMemberAsync(999);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task SearchMembersAsync_WithSearchTerm_ShouldReturnMatchingMembers()
        {
            // Arrange
            var members = new List<Member>
            {
                new Member { Id = 1, FirstName = "John", LastName = "Doe", Email = "john@email.com" },
                new Member { Id = 2, FirstName = "Jane", LastName = "Smith", Email = "jane@email.com" }
            };

            _mockMemberRepository.Setup(repo => repo.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Member, bool>>>()))
                .ReturnsAsync(members.Where(m => m.FirstName.Contains("John")).ToList());

            // Act
            var result = await _memberService.SearchMembersAsync("John");

            // Assert
            result.Should().HaveCount(1);
            result.First().FirstName.Should().Be("John");
        }

        [Fact]
        public async Task IsMemberActiveAsync_WhenMemberIsActive_ShouldReturnTrue()
        {
            // Arrange
            var member = new Member { Id = 1, IsActive = true };

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(member);

            // Act
            var result = await _memberService.IsMemberActiveAsync(1);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task IsMemberActiveAsync_WhenMemberIsInactive_ShouldReturnFalse()
        {
            // Arrange
            var member = new Member { Id = 1, IsActive = false };

            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(member);

            // Act
            var result = await _memberService.IsMemberActiveAsync(1);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task IsMemberActiveAsync_WhenMemberDoesNotExist_ShouldReturnFalse()
        {
            // Arrange
            _mockMemberRepository.Setup(repo => repo.GetByIdAsync(999))
                .ReturnsAsync((Member)null);

            // Act
            var result = await _memberService.IsMemberActiveAsync(999);

            // Assert
            result.Should().BeFalse();
        }
    }
}