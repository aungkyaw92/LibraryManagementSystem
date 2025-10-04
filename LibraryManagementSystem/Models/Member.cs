using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    /// <summary>
    /// Represents a library member
    /// </summary>
    public class Member
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; }

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(150)]
        public string Email { get; set; }

        [Phone]
        [MaxLength(20)]
        public string PhoneNumber { get; set; }

        [MaxLength(200)]
        public string Address { get; set; }

        public DateTime MembershipDate { get; set; } = DateTime.UtcNow;

        public DateTime? MembershipExpiryDate { get; set; }

        public bool IsActive { get; set; } = true;

        [MaxLength(50)]
        public string MembershipType { get; set; } = "Standard";

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedDate { get; set; }

        // Navigation property
        public virtual ICollection<Loan> Loans { get; set; }

        [NotMapped]
        public string FullName => $"{FirstName} {LastName}";

        public Member()
        {
            Loans = new HashSet<Loan>();
        }
    }
}