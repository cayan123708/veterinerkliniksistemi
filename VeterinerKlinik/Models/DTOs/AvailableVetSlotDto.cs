namespace VeterinerKlinik.Models.DTOs
{
    public class AvailableVetSlotDto
    {
        public int VeterinarianId { get; set; }
        public string VeterinarianName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public string Date { get; set; } = string.Empty;
        public string WorkingHours { get; set; } = string.Empty;
        public List<string> AvailableSlots { get; set; } = new();
    }
}