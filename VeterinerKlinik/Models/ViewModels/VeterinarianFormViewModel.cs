using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Models.ViewModels
{
    public class VeterinarianFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad Soyad 3 ile 100 karakter arasında olmalıdır.")]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "Uzmanlık alanı 2 ile 150 karakter arasında olmalıdır.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string Specialty { get; set; } = string.Empty;

        [Display(Name = "Mevcut Veteriner Hesabı")]
        public string? UserId { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "Yeni Hesap E-posta (Opsiyonel)")]
        public string? NewUserEmail { get; set; }

        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Hesap Şifresi")]
        public string? NewUserPassword { get; set; }

        [StringLength(100, MinimumLength = 3, ErrorMessage = "Yeni şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre Sıfırla (Opsiyonel)")]
        public string? ResetPassword { get; set; }

        public List<int> SelectedServiceIds { get; set; } = new();

        public List<DayAvailabilityInput> Availabilities { get; set; } = new();

        public List<ServiceOption> AvailableServices { get; set; } = new();

        public List<SelectListItem> AvailableUsers { get; set; } = new();
    }

    public class ServiceOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
    }

    public class DayAvailabilityInput
    {
        public DayOfWeek DayOfWeek { get; set; }
        public string DayName { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
        public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);
        public TimeSpan EndTime { get; set; } = new TimeSpan(17, 0, 0);
    }
}