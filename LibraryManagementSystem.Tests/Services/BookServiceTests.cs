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
    public class BookServiceTests
    {
        private readonly Mock<IRepository<Book>> _mockBookRepository;
        private readonly Mock<ILogger<BookService>> _mockLogger;
        private readonly BookService _bookService;

        public BookServiceTests()
        {
            _mockBookRepository = new Mock<IRepository<Book>>();
            _mockLogger = new Mock<ILogger<BookService>>();
            _bookService = new BookService(_mockBookRepository.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task GetAllBooksAsync_ShouldReturnAllBooks()
        {
            // Arrange
            var books = new List<Book>
            {
                new Book { Id = 1, Title = "Book 1", ISBN = "1234567890123", Author = "Author 1", TotalCopies = 5, AvailableCopies = 5 },
                new Book { Id = 2, Title = "Book 2", ISBN = "1234567890124", Author = "Author 2", TotalCopies = 3, AvailableCopies = 3 }
            };

            _mockBookRepository.Setup(repo => repo.GetAllAsync())
                .ReturnsAsync(books);

            // Act
            var result = await _bookService.GetAllBooksAsync();

            // Assert
            result.Should().HaveCount(2);
            result.Should().Contain(b => b.Title == "Book 1");
            result.Should().Contain(b => b.Title == "Book 2");
        }

        [Fact]
        public async Task GetBookByIdAsync_WhenBookExists_ShouldReturnBook()
        {
            // Arrange
            var book = new Book
            {
                Id = 1,
                Title = "Test Book",
                ISBN = "1234567890123",
                Author = "Test Author",
                TotalCopies = 5,
                AvailableCopies = 5
            };

            _mockBookRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(book);

            // Act
            var result = await _bookService.GetBookByIdAsync(1);

            // Assert
            result.Should().NotBeNull();
            result.Title.Should().Be("Test Book");
            result.Author.Should().Be("Test Author");
        }

        [Fact]
        public async Task GetBookByIdAsync_WhenBookDoesNotExist_ShouldReturnNull()
        {
            // Arrange
            _mockBookRepository.Setup(repo => repo.GetByIdAsync(999))
                .ReturnsAsync((Book)null);

            // Act
            var result = await _bookService.GetBookByIdAsync(999);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task CreateBookAsync_WithValidData_ShouldCreateBook()
        {
            // Arrange
            var createBookDto = new CreateBookDto
            {
                Title = "New Book",
                ISBN = "9876543210123",
                Author = "New Author",
                Publisher = "Publisher",
                PublicationYear = 2023,
                Genre = "Fiction",
                TotalCopies = 5
            };

            _mockBookRepository.Setup(repo => repo.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Book, bool>>>()))
                .ReturnsAsync(new List<Book>());

            _mockBookRepository.Setup(repo => repo.AddAsync(It.IsAny<Book>()))
                .ReturnsAsync((Book b) => { b.Id = 1; return b; });

            // Act
            var result = await _bookService.CreateBookAsync(createBookDto);

            // Assert
            result.Should().NotBeNull();
            result.Title.Should().Be("New Book");
            result.ISBN.Should().Be("9876543210123");
            result.AvailableCopies.Should().Be(5);
        }

        [Fact]
        public async Task CreateBookAsync_WithDuplicateISBN_ShouldThrowException()
        {
            // Arrange
            var createBookDto = new CreateBookDto
            {
                Title = "Duplicate Book",
                ISBN = "1234567890123",
                Author = "Author",
                TotalCopies = 5
            };

            var existingBook = new Book { Id = 1, ISBN = "1234567890123" };

            _mockBookRepository.Setup(repo => repo.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Book, bool>>>()))
                .ReturnsAsync(new List<Book> { existingBook });

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _bookService.CreateBookAsync(createBookDto)
            );
        }

        [Fact]
        public async Task IsBookAvailableAsync_WhenBookIsAvailable_ShouldReturnTrue()
        {
            // Arrange
            var book = new Book
            {
                Id = 1,
                AvailableCopies = 3,
                IsActive = true
            };

            _mockBookRepository.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(book);

            // Act
            var result = await _bookService.IsBookAvailableAsync(1);

            // Assert
            result.Should().BeTrue();
        }
    }
}