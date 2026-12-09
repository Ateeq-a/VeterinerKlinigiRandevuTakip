
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuTakip.Models
{
    public class VaccineRecord
    {
        public int Id { get; set; }

        [Required]
        public int PetId { get; set; }

        public Pet? Pet { get; set; }

        [Required]
        [StringLength(100)]
        public string VaccineName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateAdministered { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime NextDoseDate { get; set; }
    }
}
