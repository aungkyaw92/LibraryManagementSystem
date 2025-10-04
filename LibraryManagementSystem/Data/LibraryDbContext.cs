using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Data
{
    /// <summary>
    /// Database context for the Library Management System
    /// </summary>
    public class LibraryDbContext : DbContext
    {
        public LibraryDbContext(DbContextOptions<LibraryDbContext> options)
            : base(options)
        {
        }

        public DbSet<Book> Books { get; set; }
        public DbSet<Member> Members { get; set; }
        public DbSet<Loan> Loans { get; set; }
        public DbSet<Library> Libraries { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Book configuration
            modelBuilder.Entity<Book>(entity =>
            {
                entity.HasIndex(e => e.ISBN).IsUnique();
                entity.Property(e => e.Title).IsRequired();
                entity.Property(e => e.Author).IsRequired();
            });

            // Member configuration
            modelBuilder.Entity<Member>(entity =>
            {
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.FirstName).IsRequired();
                entity.Property(e => e.LastName).IsRequired();
            });

            // Loan configuration
            modelBuilder.Entity<Loan>(entity =>
            {
                entity.HasOne(l => l.Book)
                    .WithMany(b => b.Loans)
                    .HasForeignKey(l => l.BookId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(l => l.Member)
                    .WithMany(m => m.Loans)
                    .HasForeignKey(l => l.MemberId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => new { e.BookId, e.MemberId, e.BorrowDate });
            });

            // Library configuration
            modelBuilder.Entity<Library>(entity =>
            {
                entity.Property(e => e.Name).IsRequired();
                entity.Property(e => e.Address).IsRequired();
            });

            // Seed data
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            // Seed Library
            modelBuilder.Entity<Library>().HasData(
                new Library
                {
                    Id = 1,
                    Name = "Central City Library",
                    Address = "123 Main Street",
                    City = "Springfield",
                    State = "IL",
                    ZipCode = "62701",
                    PhoneNumber = "555-0100",
                    Email = "info@centrallibrary.com",
                    MaxBooksPerMember = 5,
                    LoanPeriodDays = 14,
                    LateFeePerDay = 0.50m
                }
            );

            // Seed Books
            modelBuilder.Entity<Book>().HasData(
                new Book
                {
                    Id = 1,
                    Title = "The Great Gatsby",
                    ISBN = "9780743273565",
                    Author = "F. Scott Fitzgerald",
                    Publisher = "Scribner",
                    PublicationYear = 1925,
                    Genre = "Classic Fiction",
                    TotalCopies = 5,
                    AvailableCopies = 5
                },
                new Book
                {
                    Id = 2,
                    Title = "To Kill a Mockingbird",
                    ISBN = "9780061120084",
                    Author = "Harper Lee",
                    Publisher = "Harper Perennial",
                    PublicationYear = 1960,
                    Genre = "Classic Fiction",
                    TotalCopies = 3,
                    AvailableCopies = 3
                },
                new Book
                {
                    Id = 3,
                    Title = "1984",
                    ISBN = "9780451524935",
                    Author = "George Orwell",
                    Publisher = "Signet Classic",
                    PublicationYear = 1949,
                    Genre = "Dystopian Fiction",
                    TotalCopies = 4,
                    AvailableCopies = 4
                }
            );

            // Seed Members
            modelBuilder.Entity<Member>().HasData(
                new Member
                {
                    Id = 1,
                    FirstName = "John",
                    LastName = "Doe",
                    Email = "john.doe@email.com",
                    PhoneNumber = "555-0101",
                    Address = "456 Oak Avenue",
                    MembershipType = "Standard",
                    MembershipExpiryDate = DateTime.UtcNow.AddYears(1)
                },
                new Member
                {
                    Id = 2,
                    FirstName = "Jane",
                    LastName = "Smith",
                    Email = "jane.smith@email.com",
                    PhoneNumber = "555-0102",
                    Address = "789 Pine Street",
                    MembershipType = "Premium",
                    MembershipExpiryDate = DateTime.UtcNow.AddYears(1)
                }
            );
        }
    }
}