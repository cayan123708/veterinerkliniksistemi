namespace VeterinerKlinik.Models.Entities
{
    public class VeterinarianAvailability
    {
        public int Id { get; set; }

        public int VeterinarianId { get; set; }
        public Veterinarian Veterinarian { get; set; } = null!;

        public DayOfWeek DayOfWeek { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }
    }
}