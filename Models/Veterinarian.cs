
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;

namespace VeterinerKlinigiRandevuTakip.Models
{
    [Index(nameof(IdentityUserId), IsUnique = true)]
    public class Veterinarian
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Specialization { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        public int ClinicId { get; set; }

        public Clinic? Clinic { get; set; }

        public bool IsActive { get; set; } = true;

        // Link veterinarian to ASP.NET Identity account
        [StringLength(450)]
        public string? IdentityUserId { get; set; }

        [ForeignKey(nameof(IdentityUserId))]
        public ApplicationUser? IdentityUser { get; set; }
    }
}
