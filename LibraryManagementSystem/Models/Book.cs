using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    /// <summary>
    /// Represents a book in the library system
    /// </summary>
    public class Book
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; }

        [Required]
        [MaxLength(13)]
        public string ISBN { get; set; }

        [Required]
        [MaxLength(100)]
        public string Author { get; set; }

        [MaxLength(50)]
        public string Publisher { get; set; }

        [Range(1800, 2100)]
        public int PublicationYear { get; set; }

        [MaxLength(100)]
        public string Genre { get; set; }

        [Range(1, 10000)]
        public int TotalCopies { get; set; }

        [Range(0, 10000)]
        public int AvailableCopies { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedDate { get; set; }

        // Navigation property
        public virtual ICollection<Loan> Loans { get; set; }

        public Book()
        {
            Loans = new HashSet<Loan>();
        }
    }
}