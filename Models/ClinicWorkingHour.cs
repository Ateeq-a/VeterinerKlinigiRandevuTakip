
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuTakip.Models
{
    public class ClinicWorkingHour
    {
        public int Id { get; set; }

        public int ClinicId { get; set; }

        public Clinic? Clinic { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly OpeningTime { get; set; }

        public TimeOnly ClosingTime { get; set; }

        public bool IsClosed { get; set; }
    }
}
