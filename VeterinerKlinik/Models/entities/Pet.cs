using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities
{
    public class Pet
    {
        public int Id { get; set; }

        [Required]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Species { get; set; } = string.Empty;

        [Required]
        [StringLength(80)]
        public string Breed { get; set; } = string.Empty;

        public DateTime BirthDate { get; set; }

        [Range(0.1, 200)]
        public double WeightKg { get; set; }

        [StringLength(300)]
        public string? PhotoPath { get; set; }

        [Required]
        public string OwnerId { get; set; } = string.Empty;

        public ApplicationUser Owner { get; set; } = null!;

        public ICollection<VaccineRecord> VaccineRecords { get; set; } = new List<VaccineRecord>();

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}