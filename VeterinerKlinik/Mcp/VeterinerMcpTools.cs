using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinerKlinik.Services;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Mcp
{
    [McpServerToolType]
    public class VeterinerMcpTools
    {
        private readonly IVetService _vetService;
        private readonly IVaccineService _vaccineService;
        private readonly IPetService _petService;
        private readonly IAppointmentService _appointmentService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public VeterinerMcpTools(
            IVetService vetService,
            IVaccineService vaccineService,
            IPetService petService,
            IAppointmentService appointmentService,
            IHttpContextAccessor httpContextAccessor)
        {
            _vetService = vetService;
            _vaccineService = vaccineService;
            _petService = petService;
            _appointmentService = appointmentService;
            _httpContextAccessor = httpContextAccessor;
        }

        private string? GetAuthenticatedUserId()
            => _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirli bir hizmet ve tarih için o gün çalışan uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
        public async Task<string> UygunSaatlerAsync(
            [Description("Hizmet ID değeri (ör. 1: Genel Muayene, 2: Aşı Uygulaması, 3: Kısırlaştırma, 4: Diş Temizliği, 5: Tıraş ve Bakım)")]
            int hizmetId,
            [Description("Sorgulanacak tarih (yyyy-MM-dd formatında, ör. 2026-12-21)")]
            string tarih)
        {
            if (!DateTime.TryParseExact(
                tarih?.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Tarih formatı geçersiz. Lütfen yyyy-MM-dd formatında giriniz (ör. 2026-12-21)."
                }, JsonOptions);
            }

            var result = await _vetService.GetAvailableSlotsAsync(hizmetId, parsedDate);
            if (!result.Succeeded)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    hataTuru = result.ErrorType.ToString(),
                    mesaj = result.ErrorMessage
                }, JsonOptions);
            }

            var slots = result.Data!;
            return JsonSerializer.Serialize(new
            {
                basarili = true,
                hizmetId,
                tarih = parsedDate.ToString("yyyy-MM-dd"),
                uygunHekimSayisi = slots.Count,
                mesaj = slots.Count == 0
                    ? "Seçilen tarih ve hizmet için çalışan veteriner hekim bulunamadı."
                    : $"{slots.Count} veteriner hekim için müsaitlik bilgileri listelendi.",
                hekimler = slots
            }, JsonOptions);
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Yalnızca yetkili kullanıcının kendi evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını getirir.")]
        public async Task<string> AsiTakvimiAsync(
            [Description("Yetkili kullanıcının kendi evcil hayvanının adı (ör. Pamuk veya Karabaş)")]
            string hayvanAdi)
        {
            var userId = GetAuthenticatedUserId();
            if (string.IsNullOrWhiteSpace(userId))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    hataTuru = "Unauthorized",
                    mesaj = "Kullanıcı kimliği doğrulanamadı."
                }, JsonOptions);
            }

            var result = await _vaccineService.GetPetVaccineScheduleByPetNameAsync(hayvanAdi, userId);
            if (!result.Succeeded)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    hataTuru = result.ErrorType.ToString(),
                    mesaj = result.ErrorMessage
                }, JsonOptions);
            }

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                takvim = result.Data
            }, JsonOptions);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Yetkili kullanıcı adına belirtilen evcil hayvan için 'Bekliyor' durumunda randevu oluşturur; çalışma saati veya randevu çakışması varsa nedenini açıklar.")]
        public async Task<string> RandevuOlusturAsync(
            [Description("Yetkili kullanıcının kendi evcil hayvanının adı (ör. Pamuk)")]
            string hayvanAdi,
            [Description("Hizmet ID değeri (ör. 1)")]
            int hizmetId,
            [Description("Veteriner hekim ID değeri (ör. 1)")]
            int veterinerId,
            [Description("Randevu başlangıç tarih ve saati (yyyy-MM-dd HH:mm veya yyyy-MM-ddTHH:mm formatında, ör. 2026-12-22 11:00)")]
            string tarihSaat)
        {
            var userId = GetAuthenticatedUserId();
            if (string.IsNullOrWhiteSpace(userId))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    hataTuru = "Unauthorized",
                    mesaj = "Kullanıcı kimliği doğrulanamadı."
                }, JsonOptions);
            }

            // 1. Hayvanı yalnızca doğrulanmış kullanıcının kendi kayıtları arasında ara (veri izolasyonu)
            var petResult = await _petService.GetPetByNameForOwnerAsync(hayvanAdi, userId);
            if (!petResult.Succeeded)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    hataTuru = petResult.ErrorType.ToString(),
                    mesaj = petResult.ErrorMessage
                }, JsonOptions);
            }

            // 2. Tarih ve saat değerini ayrıştır
            string[] acceptedFormats =
            {
                "yyyy-MM-dd HH:mm",
                "yyyy-MM-ddTHH:mm",
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-ddTHH:mm:ss",
                "dd.MM.yyyy HH:mm"
            };

            if (!DateTime.TryParseExact(
                tarihSaat?.Trim(),
                acceptedFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedStartTime))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    hataTuru = ServiceErrorType.Validation.ToString(),
                    mesaj = "Tarih ve saat formatı geçersiz. Lütfen 'yyyy-MM-dd HH:mm' formatında giriniz (ör. 2026-12-22 11:00)."
                }, JsonOptions);
            }

            // 3. Ortak AppointmentService üzerinden tüm müsaitlik ve çakışma kontrolleriyle randevu oluştur
            var createResult = await _appointmentService.CreateAppointmentAsync(
                petResult.Data!.Id,
                hizmetId,
                veterinerId,
                parsedStartTime,
                userId,
                isAdmin: false);

            if (!createResult.Succeeded)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    hataTuru = createResult.ErrorType.ToString(),
                    mesaj = createResult.ErrorMessage
                }, JsonOptions);
            }

            var created = createResult.Data!;
            return JsonSerializer.Serialize(new
            {
                basarili = true,
                mesaj = "Randevu talebiniz 'Bekliyor' durumunda başarıyla oluşturuldu.",
                randevu = new
                {
                    id = created.Id,
                    evcilHayvan = created.Pet.Name,
                    hizmet = created.Service.Name,
                    veteriner = created.Veterinarian.FullName,
                    baslangic = created.StartTime.ToString("yyyy-MM-dd HH:mm"),
                    bitis = created.EndTime.ToString("yyyy-MM-dd HH:mm"),
                    sureDakika = created.DurationMinutesSnapshot,
                    ucret = created.PriceSnapshot,
                    durum = created.Status.ToString()
                }
            }, JsonOptions);
        }
    }
}