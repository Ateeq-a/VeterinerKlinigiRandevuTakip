
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuTakip.Models
{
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
    }
}
