namespace VeterinerKlinik.Models.DTOs
{
    public class VaccineRecordDto
    {
        public int Id { get; set; }
        public string VaccineName { get; set; } = string.Empty;
        public string AdministeredDate { get; set; } = string.Empty;
        public string? NextDueDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }

    public class PetVaccineScheduleDto
    {
        public int PetId { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string Species { get; set; } = string.Empty;
        public string Breed { get; set; } = string.Empty;
        public List<VaccineRecordDto> PastVaccines { get; set; } = new();
        public List<VaccineRecordDto> UpcomingVaccines { get; set; } = new();
    }
}