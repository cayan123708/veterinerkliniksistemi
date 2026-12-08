using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities
{
    public class Appointment
    {
        public int Id { get; set; }

        public int PetId { get; set; }
        public Pet Pet { get; set; } = null!;

        public int VeterinarianId { get; set; }
        public Veterinarian Veterinarian { get; set; } = null!;

        public int ServiceId { get; set; }
        public Service Service { get; set; } = null!;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public int DurationMinutesSnapshot { get; set; }

        public decimal PriceSnapshot { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

        [StringLength(1000)]
        public string? ExaminationNotes { get; set; }
    }
}