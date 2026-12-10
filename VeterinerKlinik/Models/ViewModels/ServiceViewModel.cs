using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.ViewModels
{
    public class ServiceViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 120 karakter arasında olmalıdır.")]
        [Display(Name = "Hizmet Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Süre bilgisi zorunludur.")]
        [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (Dakika)")]
        public int DurationMinutes { get; set; } = 30;

        [Required(ErrorMessage = "Ücret bilgisi zorunludur.")]
        [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
        [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
        [Display(Name = "Ücret (₺)")]
        public decimal Price { get; set; }
    }
}