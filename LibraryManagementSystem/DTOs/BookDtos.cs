using System;
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.DTOs
{
    public class BookDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string ISBN { get; set; }
        public string Author { get; set; }
        public string Publisher { get; set; }
        public int PublicationYear { get; set; }
        public string Genre { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }

    public class CreateBookDto
    {
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; }

        [Required(ErrorMessage = "ISBN is required")]
        [MaxLength(13)]
        [RegularExpression(@"^\d{13}$|^\d{10}$", ErrorMessage = "ISBN must be 10 or 13 digits")]
        public string ISBN { get; set; }

        [Required(ErrorMessage = "Author is required")]
        [MaxLength(100)]
        public string Author { get; set; }

        [MaxLength(50)]
        public string Publisher { get; set; }

        [Range(1800, 2100, ErrorMessage = "Publication year must be between 1800 and 2100")]
        public int PublicationYear { get; set; }

        [MaxLength(100)]
        public string Genre { get; set; }

        [Required]
        [Range(1, 10000, ErrorMessage = "Total copies must be between 1 and 10000")]
        public int TotalCopies { get; set; }
    }

    public class UpdateBookDto
    {
        [MaxLength(200)]
        public string Title { get; set; }

        [MaxLength(100)]
        public string Author { get; set; }

        [MaxLength(50)]
        public string Publisher { get; set; }

        [Range(1800, 2100)]
        public int? PublicationYear { get; set; }

        [MaxLength(100)]
        public string Genre { get; set; }

        [Range(1, 10000)]
        public int? TotalCopies { get; set; }

        public bool? IsActive { get; set; }
    }
}