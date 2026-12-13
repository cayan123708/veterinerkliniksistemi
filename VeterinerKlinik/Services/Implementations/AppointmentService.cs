using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Services.Implementations
{
    public class AppointmentService : IAppointmentService
    {
        private readonly ApplicationDbContext _context;

        public AppointmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Appointment>> GetAppointmentsForUserAsync(string userId, bool isAdmin, bool isVet)
        {
            IQueryable<Appointment> query = _context.Appointments
                .AsNoTracking()
                .Include(a => a.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service);

            if (isAdmin)
            {
                // Admin tüm randevuları görür
            }
            else if (isVet)
            {
                query = query.Where(a => a.Veterinarian.UserId == userId);
            }
            else
            {
                query = query.Where(a => a.Pet.OwnerId == userId);
            }

            return await query
                .OrderByDescending(a => a.StartTime)
                .ToListAsync();
        }

        public async Task<ServiceResult<Appointment>> GetAppointmentByIdAsync(
            int appointmentId,
            string userId,
            bool isAdmin,
            bool isVet)
        {
            var appointment = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
            {
                return ServiceResult<Appointment>.Fail("Randevu kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            bool hasAccess = isAdmin
                || (isVet && appointment.Veterinarian.UserId == userId)
                || appointment.Pet.OwnerId == userId;

            if (!hasAccess)
            {
                return ServiceResult<Appointment>.Fail("Bu randevuya erişim yetkiniz yok.", ServiceErrorType.Forbidden);
            }

            return ServiceResult<Appointment>.Ok(appointment);
        }

        public async Task<ServiceResult<Appointment>> CreateAppointmentAsync(
            int petId,
            int serviceId,
            int veterinarianId,
            DateTime startTime,
            string userId,
            bool isAdmin)
        {
            var normalizedStart = new DateTime(
                startTime.Year, startTime.Month, startTime.Day,
                startTime.Hour, startTime.Minute, 0);

            if (normalizedStart <= DateTime.Now)
            {
                return ServiceResult<Appointment>.Fail(
                    "Geçmiş bir tarih veya saat için randevu oluşturulamaz.",
                    ServiceErrorType.Validation);
            }

            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId);
            if (pet == null)
            {
                return ServiceResult<Appointment>.Fail("Seçilen evcil hayvan bulunamadı.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && pet.OwnerId != userId)
            {
                return ServiceResult<Appointment>.Fail(
                    "Başka bir üyeye ait evcil hayvan için randevu oluşturamazsınız.",
                    ServiceErrorType.Forbidden);
            }

            var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == serviceId);
            if (service == null)
            {
                return ServiceResult<Appointment>.Fail("Seçilen hizmet bulunamadı.", ServiceErrorType.NotFound);
            }

            var vet = await _context.Veterinarians
                .Include(v => v.VeterinarianServices)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId);

            if (vet == null)
            {
                return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bulunamadı.", ServiceErrorType.NotFound);
            }

            bool offersService = vet.VeterinarianServices.Any(vs => vs.ServiceId == serviceId);
            if (!offersService)
            {
                return ServiceResult<Appointment>.Fail(
                    $"{vet.FullName}, \"{service.Name}\" hizmetini vermemektedir.",
                    ServiceErrorType.Validation);
            }

            var normalizedEnd = normalizedStart.AddMinutes(service.DurationMinutes);
            if (normalizedEnd.Date != normalizedStart.Date)
            {
                return ServiceResult<Appointment>.Fail(
                    "Randevu bitiş saati gün sonunu aşamaz.",
                    ServiceErrorType.Validation);
            }

            var dayAvailabilities = vet.Availabilities
                .Where(a => a.DayOfWeek == normalizedStart.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            if (dayAvailabilities.Count == 0)
            {
                return ServiceResult<Appointment>.Fail(
                    $"{vet.FullName}, {GetTurkishDayName(normalizedStart.DayOfWeek)} günü çalışmamaktadır.",
                    ServiceErrorType.Conflict);
            }

            var startTod = normalizedStart.TimeOfDay;
            var endTod = normalizedEnd.TimeOfDay;

            bool fitsAvailability = dayAvailabilities.Any(av =>
                startTod >= av.StartTime && endTod <= av.EndTime);

            if (!fitsAvailability)
            {
                var hoursText = string.Join(", ",
                    dayAvailabilities.Select(av => $"{av.StartTime:hh\\:mm} - {av.EndTime:hh\\:mm}"));

                return ServiceResult<Appointment>.Fail(
                    $"{vet.FullName} {GetTurkishDayName(normalizedStart.DayOfWeek)} günü yalnızca {hoursText} saatleri arasında müsaittir. " +
                    $"Seçilen randevu ({normalizedStart:HH:mm} - {normalizedEnd:HH:mm}, {service.DurationMinutes} dk) çalışma saatleri dışındadır.",
                    ServiceErrorType.Conflict);
            }

            var vetConflict = await _context.Appointments
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.VeterinarianId == veterinarianId
                    && a.Status != AppointmentStatus.Reddedildi
                    && a.Status != AppointmentStatus.IptalEdildi
                    && normalizedStart < a.EndTime
                    && normalizedEnd > a.StartTime);

            if (vetConflict != null)
            {
                return ServiceResult<Appointment>.Fail(
                    $"Randevu çakışması: {vet.FullName} için {vetConflict.StartTime:dd.MM.yyyy HH:mm} - {vetConflict.EndTime:HH:mm} saatleri arasında aktif bir randevu bulunmaktadır. " +
                    $"Seçtiğiniz aralık ({normalizedStart:HH:mm} - {normalizedEnd:HH:mm}, {service.DurationMinutes} dk) bu randevuyla çakışmaktadır.",
                    ServiceErrorType.Conflict);
            }

            var petConflict = await _context.Appointments
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.PetId == petId
                    && a.Status != AppointmentStatus.Reddedildi
                    && a.Status != AppointmentStatus.IptalEdildi
                    && normalizedStart < a.EndTime
                    && normalizedEnd > a.StartTime);

            if (petConflict != null)
            {
                return ServiceResult<Appointment>.Fail(
                    $"{pet.Name} için {petConflict.StartTime:dd.MM.yyyy HH:mm} - {petConflict.EndTime:HH:mm} saatleri arasında zaten başka bir randevu bulunmaktadır.",
                    ServiceErrorType.Conflict);
            }

            var appointment = new Appointment
            {
                PetId = pet.Id,
                VeterinarianId = vet.Id,
                ServiceId = service.Id,
                StartTime = normalizedStart,
                EndTime = normalizedEnd,
                DurationMinutesSnapshot = service.DurationMinutes,
                PriceSnapshot = service.Price,
                Status = AppointmentStatus.Bekliyor
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            var created = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service)
                .FirstAsync(a => a.Id == appointment.Id);

            return ServiceResult<Appointment>.Ok(created);
        }

        public async Task<ServiceResult> ApproveAppointmentAsync(int appointmentId, string userId, bool isAdmin, bool isVet)
        {
            var check = await GetManageableAppointmentAsync(appointmentId, userId, isAdmin, isVet);
            if (!check.Succeeded)
            {
                return check;
            }

            var appointment = check.Data!;
            if (appointment.Status != AppointmentStatus.Bekliyor)
            {
                return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.", ServiceErrorType.Validation);
            }

            appointment.Status = AppointmentStatus.Onaylandi;
            await _context.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> RejectAppointmentAsync(int appointmentId, string userId, bool isAdmin, bool isVet)
        {
            var check = await GetManageableAppointmentAsync(appointmentId, userId, isAdmin, isVet);
            if (!check.Succeeded)
            {
                return check;
            }

            var appointment = check.Data!;
            if (appointment.Status != AppointmentStatus.Bekliyor)
            {
                return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular reddedilebilir.", ServiceErrorType.Validation);
            }

            appointment.Status = AppointmentStatus.Reddedildi;
            await _context.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> CompleteAppointmentAsync(
            int appointmentId,
            string? examinationNotes,
            string userId,
            bool isAdmin,
            bool isVet)
        {
            var check = await GetManageableAppointmentAsync(appointmentId, userId, isAdmin, isVet);
            if (!check.Succeeded)
            {
                return check;
            }

            var appointment = check.Data!;
            if (appointment.Status != AppointmentStatus.Onaylandi)
            {
                return ServiceResult.Fail("Yalnızca 'Onaylandı' durumundaki randevular tamamlanabilir.", ServiceErrorType.Validation);
            }

            if (!string.IsNullOrWhiteSpace(examinationNotes))
            {
                var trimmed = examinationNotes.Trim();
                if (trimmed.Length > 1000)
                {
                    return ServiceResult.Fail("Muayene notu en fazla 1000 karakter olabilir.", ServiceErrorType.Validation);
                }
                appointment.ExaminationNotes = trimmed;
            }

            appointment.Status = AppointmentStatus.Tamamlandi;
            await _context.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> UpdateExaminationNotesAsync(
            int appointmentId,
            string examinationNotes,
            string userId,
            bool isAdmin,
            bool isVet)
        {
            var check = await GetManageableAppointmentAsync(appointmentId, userId, isAdmin, isVet);
            if (!check.Succeeded)
            {
                return check;
            }

            var appointment = check.Data!;
            if (appointment.Status != AppointmentStatus.Tamamlandi)
            {
                return ServiceResult.Fail("Muayene notu yalnızca 'Tamamlandı' durumundaki randevulara girilebilir.", ServiceErrorType.Validation);
            }

            var trimmed = examinationNotes?.Trim() ?? string.Empty;
            if (trimmed.Length < 5 || trimmed.Length > 1000)
            {
                return ServiceResult.Fail("Muayene notu 5 ile 1000 karakter arasında olmalıdır.", ServiceErrorType.Validation);
            }

            appointment.ExaminationNotes = trimmed;
            await _context.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> CancelAppointmentAsync(int appointmentId, string userId, bool isAdmin)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
            {
                return ServiceResult.Fail("Randevu kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && appointment.Pet.OwnerId != userId)
            {
                return ServiceResult.Fail("Bu randevuyu iptal etme yetkiniz yok.", ServiceErrorType.Forbidden);
            }

            if (appointment.Status == AppointmentStatus.Tamamlandi)
            {
                return ServiceResult.Fail("Tamamlanmış bir randevu iptal edilemez.", ServiceErrorType.Validation);
            }

            if (appointment.Status == AppointmentStatus.Reddedildi || appointment.Status == AppointmentStatus.IptalEdildi)
            {
                return ServiceResult.Fail("Bu randevu zaten pasif durumdadır.", ServiceErrorType.Validation);
            }

            appointment.Status = AppointmentStatus.IptalEdildi;
            await _context.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> DeleteAppointmentAsync(int appointmentId, string userId, bool isAdmin)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
            {
                return ServiceResult.Fail("Randevu kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && appointment.Pet.OwnerId != userId)
            {
                return ServiceResult.Fail("Bu randevuyu silme yetkiniz yok.", ServiceErrorType.Forbidden);
            }

            if (!isAdmin && (appointment.Status == AppointmentStatus.Onaylandi || appointment.Status == AppointmentStatus.Tamamlandi))
            {
                return ServiceResult.Fail(
                    "Onaylanmış veya tamamlanmış randevular silinemez; onaylı randevuları iptal edebilirsiniz.",
                    ServiceErrorType.Validation);
            }

            _context.Appointments.Remove(appointment);
            await _context.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        private async Task<ServiceResult<Appointment>> GetManageableAppointmentAsync(
            int appointmentId,
            string userId,
            bool isAdmin,
            bool isVet)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
            {
                return ServiceResult<Appointment>.Fail("Randevu kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            bool canManage = isAdmin || (isVet && appointment.Veterinarian.UserId == userId);
            if (!canManage)
            {
                return ServiceResult<Appointment>.Fail(
                    "Bu randevu üzerinde işlem yapma yetkiniz yok.",
                    ServiceErrorType.Forbidden);
            }

            return ServiceResult<Appointment>.Ok(appointment);
        }

        private static string GetTurkishDayName(DayOfWeek day) => day switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            DayOfWeek.Sunday => "Pazar",
            _ => day.ToString()
        };
    }
}