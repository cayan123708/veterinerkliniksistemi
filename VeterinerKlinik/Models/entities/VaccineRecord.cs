using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities
{
    public class VaccineRecord
    {
        public int Id { get; set; }

        public int PetId { get; set; }
        public Pet Pet { get; set; } = null!;

        [Required]
        [StringLength(120)]
        public string VaccineName { get; set; } = string.Empty;

        public DateTime AdministeredDate { get; set; }

        public DateTime? NextDueDate { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}