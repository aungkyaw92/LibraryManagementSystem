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
    public class BookService : IBookService
    {
        private readonly IRepository<Book> _bookRepository;
        private readonly ILogger<BookService> _logger;

        public BookService(IRepository<Book> bookRepository, ILogger<BookService> logger)
        {
            _bookRepository = bookRepository ?? throw new ArgumentNullException(nameof(bookRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IEnumerable<BookDto>> GetAllBooksAsync()
        {
            _logger.LogInformation("Retrieving all books from repository");
            try
            {
                var books = await _bookRepository.GetAllAsync();
                _logger.LogInformation("Successfully retrieved {BookCount} books", books.Count());
                return books.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving all books");
                throw;
            }
        }

        public async Task<BookDto> GetBookByIdAsync(int id)
        {
            _logger.LogInformation("Retrieving book with ID: {BookId}", id);
            try
            {
                var book = await _bookRepository.GetByIdAsync(id);
                if (book == null)
                {
                    _logger.LogWarning("Book with ID {BookId} not found", id);
                    return null;
                }

                _logger.LogInformation("Successfully retrieved book: {BookTitle} (ID: {BookId})", book.Title, book.Id);
                return MapToDto(book);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving book with ID: {BookId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<BookDto>> SearchBooksAsync(string searchTerm)
        {
            _logger.LogInformation("Searching books with search term: '{SearchTerm}'", searchTerm);
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    _logger.LogInformation("Empty search term provided, returning all books");
                    return await GetAllBooksAsync();
                }

                var books = await _bookRepository.FindAsync(b =>
                    b.Title.Contains(searchTerm) ||
                    b.Author.Contains(searchTerm) ||
                    b.ISBN.Contains(searchTerm) ||
                    b.Genre.Contains(searchTerm));

                _logger.LogInformation("Found {BookCount} books matching search term: '{SearchTerm}'", books.Count(), searchTerm);
                return books.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while searching books with term: '{SearchTerm}'", searchTerm);
                throw;
            }
        }

        public async Task<IEnumerable<BookDto>> GetAvailableBooksAsync()
        {
            _logger.LogInformation("Retrieving available books");
            try
            {
                var books = await _bookRepository.FindAsync(b => b.AvailableCopies > 0 && b.IsActive);
                _logger.LogInformation("Found {AvailableBookCount} available books", books.Count());
                return books.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving available books");
                throw;
            }
        }

        public async Task<BookDto> CreateBookAsync(CreateBookDto createBookDto)
        {
            _logger.LogInformation("Attempting to create new book: {BookTitle} by {Author}", createBookDto.Title, createBookDto.Author);
            try
            {
                if (createBookDto == null)
                {
                    _logger.LogError("CreateBookDto is null");
                    throw new ArgumentNullException(nameof(createBookDto));
                }

                // Check for duplicate ISBN
                var existingBooks = await _bookRepository.FindAsync(b => b.ISBN == createBookDto.ISBN);
                if (existingBooks.Any())
                {
                    _logger.LogWarning("Attempted to create book with duplicate ISBN: {ISBN}. Book creation failed", createBookDto.ISBN);
                    throw new InvalidOperationException($"A book with ISBN {createBookDto.ISBN} already exists.");
                }

                var book = new Book
                {
                    Title = createBookDto.Title,
                    ISBN = createBookDto.ISBN,
                    Author = createBookDto.Author,
                    Publisher = createBookDto.Publisher,
                    PublicationYear = createBookDto.PublicationYear,
                    Genre = createBookDto.Genre,
                    TotalCopies = createBookDto.TotalCopies,
                    AvailableCopies = createBookDto.TotalCopies,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                };

                var createdBook = await _bookRepository.AddAsync(book);
                _logger.LogInformation("Successfully created book with ID: {BookId}, Title: '{BookTitle}', ISBN: {ISBN}",
                    createdBook.Id, createdBook.Title, createdBook.ISBN);

                return MapToDto(createdBook);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Book creation validation failed for: {BookTitle}", createBookDto?.Title);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating book: {BookTitle}", createBookDto?.Title);
                throw;
            }
        }

        public async Task<BookDto> UpdateBookAsync(int id, UpdateBookDto updateBookDto)
        {
            _logger.LogInformation("Attempting to update book with ID: {BookId}", id);
            try
            {
                if (updateBookDto == null)
                {
                    _logger.LogError("UpdateBookDto is null for book ID: {BookId}", id);
                    throw new ArgumentNullException(nameof(updateBookDto));
                }

                var book = await _bookRepository.GetByIdAsync(id);
                if (book == null)
                {
                    _logger.LogWarning("Book with ID {BookId} not found for update", id);
                    return null;
                }

                var originalTitle = book.Title;
                var changesMade = false;

                if (!string.IsNullOrWhiteSpace(updateBookDto.Title))
                {
                    book.Title = updateBookDto.Title;
                    changesMade = true;
                }

                if (!string.IsNullOrWhiteSpace(updateBookDto.Author))
                {
                    book.Author = updateBookDto.Author;
                    changesMade = true;
                }

                if (!string.IsNullOrWhiteSpace(updateBookDto.Publisher))
                {
                    book.Publisher = updateBookDto.Publisher;
                    changesMade = true;
                }

                if (updateBookDto.PublicationYear.HasValue)
                {
                    book.PublicationYear = updateBookDto.PublicationYear.Value;
                    changesMade = true;
                }

                if (!string.IsNullOrWhiteSpace(updateBookDto.Genre))
                {
                    book.Genre = updateBookDto.Genre;
                    changesMade = true;
                }

                if (updateBookDto.TotalCopies.HasValue)
                {
                    var difference = updateBookDto.TotalCopies.Value - book.TotalCopies;
                    book.TotalCopies = updateBookDto.TotalCopies.Value;
                    book.AvailableCopies += difference;
                    _logger.LogInformation("Updated total copies for book ID {BookId}: {OldCopies} -> {NewCopies}",
                        id, book.TotalCopies - difference, book.TotalCopies);
                    changesMade = true;
                }

                if (updateBookDto.IsActive.HasValue)
                {
                    book.IsActive = updateBookDto.IsActive.Value;
                    changesMade = true;
                }

                if (changesMade)
                {
                    book.UpdatedDate = DateTime.UtcNow;
                    var updatedBook = await _bookRepository.UpdateAsync(book);
                    _logger.LogInformation("Successfully updated book with ID: {BookId}, Title: '{BookTitle}'", id, updatedBook.Title);
                    return MapToDto(updatedBook);
                }
                else
                {
                    _logger.LogInformation("No changes made to book with ID: {BookId}", id);
                    return MapToDto(book);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating book with ID: {BookId}", id);
                throw;
            }
        }

        public async Task<bool> DeleteBookAsync(int id)
        {
            _logger.LogInformation("Attempting to delete (soft delete) book with ID: {BookId}", id);
            try
            {
                var book = await _bookRepository.GetByIdAsync(id);
                if (book == null)
                {
                    _logger.LogWarning("Book with ID {BookId} not found for deletion", id);
                    return false;
                }

                var bookTitle = book.Title;
                book.IsActive = false;
                book.UpdatedDate = DateTime.UtcNow;
                await _bookRepository.UpdateAsync(book);

                _logger.LogInformation("Successfully soft-deleted book with ID: {BookId}, Title: '{BookTitle}'", id, bookTitle);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting book with ID: {BookId}", id);
                throw;
            }
        }

        public async Task<bool> IsBookAvailableAsync(int id)
        {
            _logger.LogInformation("Checking availability for book with ID: {BookId}", id);
            try
            {
                var book = await _bookRepository.GetByIdAsync(id);
                if (book == null)
                {
                    _logger.LogWarning("Book with ID {BookId} not found when checking availability", id);
                    return false;
                }

                var isAvailable = book.AvailableCopies > 0 && book.IsActive;
                _logger.LogInformation("Book ID {BookId} availability check: {IsAvailable} (Available Copies: {AvailableCopies}, IsActive: {IsActive})",
                    id, isAvailable, book.AvailableCopies, book.IsActive);

                return isAvailable;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while checking availability for book ID: {BookId}", id);
                throw;
            }
        }

        private BookDto MapToDto(Book book)
        {
            return new BookDto
            {
                Id = book.Id,
                Title = book.Title,
                ISBN = book.ISBN,
                Author = book.Author,
                Publisher = book.Publisher,
                PublicationYear = book.PublicationYear,
                Genre = book.Genre,
                TotalCopies = book.TotalCopies,
                AvailableCopies = book.AvailableCopies,
                IsActive = book.IsActive,
                CreatedDate = book.CreatedDate,
                UpdatedDate = book.UpdatedDate
            };
        }
    }
}