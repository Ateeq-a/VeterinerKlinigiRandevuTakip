
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuTakip.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public int PetId { get; set; }

        public Pet? Pet { get; set; }

        [Required]
        public int VeterinarianId { get; set; }

        public Veterinarian? Veterinarian { get; set; }

        [Required]
        public int ServiceId { get; set; }

        public Service? Service { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Range(1, 1440)]
        public int DurationMinutes { get; set; }

        [Range(0, 1000000)]
        public decimal Price { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        [StringLength(2000)]
        public string? ExaminationNote { get; set; }
    }
}
