using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymMembership.Data.Entities
{
    /// <summary>
    /// Represents a gym member record stored in the Members table.
    /// </summary>
    public class Members : IAuditable
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(20)]
        public string MemberCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [MaxLength(15)]
        public string Gender { get; set; } = "Male";

        [MaxLength(250)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Category { get; set; } = "Aerobics";

        [Column(TypeName = "decimal(10,2)")]
        public decimal MonthlyFee { get; set; } = 500m;

        public DateTime RegistrationDate { get; set; } = DateTime.Today;

        public DateTime ExpirationDate { get; set; } = DateTime.Today.AddMonths(1);

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Member is active if the expiration date is today or in the future.
        /// </summary>
        [NotMapped]
        public bool IsActive => ExpirationDate.Date >= DateTime.Today;

        /// <summary>
        /// Display status string ("Active" or "Expired").
        /// </summary>
        [NotMapped]
        public string Status => IsActive ? "Active" : "Expired";
    }
}
