
namespace VeterinerKlinigiRandevuTakip.DTOs
{
    public class VaccineRecordDto
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        public string PetName { get; set; } = string.Empty;

        public string VaccineName { get; set; } = string.Empty;

        public DateTime DateAdministered { get; set; }

        public DateTime NextDoseDate { get; set; }

        public string NextDoseStatus { get; set; } = string.Empty;
    }
}
