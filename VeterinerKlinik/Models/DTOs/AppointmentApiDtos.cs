using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.DTOs
{
    public class CreateAppointmentRequestDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan ID giriniz.")]
        public int PetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet ID giriniz.")]
        public int ServiceId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner hekim ID giriniz.")]
        public int VeterinarianId { get; set; }

        [Required(ErrorMessage = "Başlangıç tarih ve saati (startTime) zorunludur.")]
        public DateTime? StartTime { get; set; }
    }

    public class AppointmentDto
    {
        public int Id { get; set; }
        public int PetId { get; set; }
        public string PetName { get; set; } = string.Empty;
        public int VeterinarianId { get; set; }
        public string VeterinarianName { get; set; } = string.Empty;
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ExaminationNotes { get; set; }
    }
}