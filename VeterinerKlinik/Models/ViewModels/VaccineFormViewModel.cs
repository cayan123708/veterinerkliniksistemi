using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Models.ViewModels
{
    public class VaccineFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int PetId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 120 karakter arasında olmalıdır.")]
        [Display(Name = "Aşı Adı")]
        public string VaccineName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime AdministeredDate { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Bir Sonraki Doz Tarihi (Opsiyonel)")]
        public DateTime? NextDueDate { get; set; } = DateTime.Today.AddYears(1);

        [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
        [Display(Name = "Notlar (Opsiyonel)")]
        public string? Notes { get; set; }

        public List<SelectListItem> Pets { get; set; } = new();
    }
}