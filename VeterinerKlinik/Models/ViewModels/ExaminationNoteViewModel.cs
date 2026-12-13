using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.ViewModels
{
    public class ExaminationNoteViewModel
    {
        public int AppointmentId { get; set; }

        [Required(ErrorMessage = "Muayene notu zorunludur.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Muayene notu 5 ile 1000 karakter arasında olmalıdır.")]
        [Display(Name = "Muayene Notu")]
        public string ExaminationNotes { get; set; } = string.Empty;
    }
}