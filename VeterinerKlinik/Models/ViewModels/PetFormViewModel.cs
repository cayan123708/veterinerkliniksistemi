using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinik.Models.ViewModels
{
    public class PetFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(80, MinimumLength = 2, ErrorMessage = "Ad 2 ile 80 karakter arasında olmalıdır.")]
        [Display(Name = "Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Tür 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "Tür (Kedi, Köpek, Kuş vb.)")]
        public string Species { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(80, MinimumLength = 2, ErrorMessage = "Irk 2 ile 80 karakter arasında olmalıdır.")]
        [Display(Name = "Irk")]
        public string Breed { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime BirthDate { get; set; } = DateTime.Today.AddYears(-1);

        [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
        [Range(0.1, 200, ErrorMessage = "Kilo 0,1 ile 200 kg arasında olmalıdır.")]
        [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
        [Display(Name = "Kilo (kg)")]
        public double WeightKg { get; set; }

        [Display(Name = "Fotoğraf (Opsiyonel)")]
        public IFormFile? PhotoFile { get; set; }

        public string? ExistingPhotoPath { get; set; }

        [Display(Name = "Mevcut fotoğrafı kaldır")]
        public bool RemovePhoto { get; set; }
    }
}