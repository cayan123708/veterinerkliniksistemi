namespace VeterinerKlinik.Models.DTOs
{
    public class VeterinarianServiceItemDto
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
    }

    public class VeterinarianAvailabilityDto
    {
        public string DayOfWeek { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
    }

    public class VeterinarianDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public List<VeterinarianServiceItemDto> Services { get; set; } = new();
        public List<VeterinarianAvailabilityDto> Availabilities { get; set; } = new();
    }
}