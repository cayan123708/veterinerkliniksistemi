using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.ViewModels
{
    public class ClinicViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Klinik adı 3 ile 150 karakter arasında olmalıdır.")]
        [Display(Name = "Klinik Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres bilgisi zorunludur.")]
        [StringLength(300, MinimumLength = 5, ErrorMessage = "Adres 5 ile 300 karakter arasında olmalıdır.")]
        [Display(Name = "Adres")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(25, MinimumLength = 7, ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [Display(Name = "Açılış Saati")]
        [DataType(DataType.Time)]
        public TimeSpan OpeningTime { get; set; }

        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [Display(Name = "Kapanış Saati")]
        [DataType(DataType.Time)]
        public TimeSpan ClosingTime { get; set; }
    }
}