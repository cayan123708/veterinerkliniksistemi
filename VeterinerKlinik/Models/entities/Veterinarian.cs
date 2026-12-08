using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities
{
    public class Veterinarian
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Specialty { get; set; } = string.Empty;

        public string? UserId { get; set; }

        public ApplicationUser? User { get; set; }

        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

        public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}