
using System.ComponentModel.DataAnnotations;
using VeterinerKlinigiRandevuTakip.Data;

namespace VeterinerKlinigiRandevuTakip.Models
{
    public class Pet
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Species { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Breed { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Range(0.01, 1000)]
        public decimal WeightKg { get; set; }

        [StringLength(500)]
        public string? PhotoPath { get; set; }

        [Required]
        public string OwnerId { get; set; } = string.Empty;

        public ApplicationUser? Owner { get; set; }
    }
}
