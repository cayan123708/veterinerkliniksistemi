using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities
{
    public class Service
    {
        public int Id { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Range(5, 480)]
        public int DurationMinutes { get; set; }

        [Range(0, 100000)]
        public decimal Price { get; set; }

        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}