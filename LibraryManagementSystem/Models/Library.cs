using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    /// <summary>
    /// Represents library information and settings
    /// </summary>
    public class Library
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; }

        [Required]
        [MaxLength(300)]
        public string Address { get; set; }

        [Phone]
        [MaxLength(20)]
        public string PhoneNumber { get; set; }

        [EmailAddress]
        [MaxLength(150)]
        public string Email { get; set; }

        [MaxLength(100)]
        public string City { get; set; }

        [MaxLength(50)]
        public string State { get; set; }

        [MaxLength(20)]
        public string ZipCode { get; set; }

        public TimeSpan OpeningTime { get; set; } = new TimeSpan(9, 0, 0);

        public TimeSpan ClosingTime { get; set; } = new TimeSpan(18, 0, 0);

        public int MaxBooksPerMember { get; set; } = 5;

        public int LoanPeriodDays { get; set; } = 14;

        [Column(TypeName = "decimal(18,2)")]
        public decimal LateFeePerDay { get; set; } = 0.50m;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedDate { get; set; }
    }
}