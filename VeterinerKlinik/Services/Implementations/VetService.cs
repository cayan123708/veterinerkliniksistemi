using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Services.Implementations
{
    public class VetService : IVetService
    {
        private readonly ApplicationDbContext _context;

        public VetService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Veterinarian>> GetAllVeterinariansAsync()
        {
            return await _context.Veterinarians
                .AsNoTracking()
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .OrderBy(v => v.FullName)
                .ToListAsync();
        }

        public async Task<List<Veterinarian>> GetVeterinariansByServiceAsync(int serviceId)
        {
            return await _context.Veterinarians
                .AsNoTracking()
                .Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
                .Include(v => v.Availabilities)
                .OrderBy(v => v.FullName)
                .ToListAsync();
        }

        public async Task<ServiceResult<List<AvailableVetSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateTime date)
        {
            var service = await _context.Services
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == serviceId);

            if (service == null)
            {
                return ServiceResult<List<AvailableVetSlotDto>>.Fail(
                    "Seçilen hizmet bulunamadı.",
                    ServiceErrorType.NotFound);
            }

            var targetDate = date.Date;
            if (targetDate < DateTime.Today)
            {
                return ServiceResult<List<AvailableVetSlotDto>>.Fail(
                    "Geçmiş bir tarih için müsaitlik sorgulanamaz.",
                    ServiceErrorType.Validation);
            }

            var dayStart = targetDate;
            var dayEnd = targetDate.AddDays(1);

            var eligibleVets = await _context.Veterinarians
                .AsNoTracking()
                .Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
                .Include(v => v.Availabilities)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            var vetIds = eligibleVets.Select(v => v.Id).ToList();

            var activeAppointments = await _context.Appointments
                .AsNoTracking()
                .Where(a => vetIds.Contains(a.VeterinarianId)
                            && a.StartTime >= dayStart
                            && a.StartTime < dayEnd
                            && a.Status != AppointmentStatus.Reddedildi
                            && a.Status != AppointmentStatus.IptalEdildi)
                .ToListAsync();

            var resultList = new List<AvailableVetSlotDto>();
            var step = TimeSpan.FromMinutes(30);
            var now = DateTime.Now;

            foreach (var vet in eligibleVets)
            {
                var dayAvailabilities = vet.Availabilities
                    .Where(a => a.DayOfWeek == targetDate.DayOfWeek)
                    .OrderBy(a => a.StartTime)
                    .ToList();

                if (dayAvailabilities.Count == 0)
                {
                    continue;
                }

                var vetAppointments = activeAppointments
                    .Where(a => a.VeterinarianId == vet.Id)
                    .ToList();

                var freeSlots = new List<string>();

                foreach (var availability in dayAvailabilities)
                {
                    var current = availability.StartTime;
                    while (true)
                    {
                        var candidateStart = targetDate.Add(current);
                        var candidateEnd = candidateStart.AddMinutes(service.DurationMinutes);

                        if (candidateEnd > targetDate.Add(availability.EndTime))
                        {
                            break;
                        }

                        bool isPast = targetDate == DateTime.Today && candidateStart <= now;
                        bool hasConflict = vetAppointments.Any(existing =>
                            candidateStart < existing.EndTime && candidateEnd > existing.StartTime);

                        if (!isPast && !hasConflict)
                        {
                            freeSlots.Add(candidateStart.ToString("HH:mm"));
                        }

                        current = current.Add(step);
                    }
                }

                var workingHoursText = string.Join(", ",
                    dayAvailabilities.Select(a => $"{a.StartTime:hh\\:mm}-{a.EndTime:hh\\:mm}"));

                resultList.Add(new AvailableVetSlotDto
                {
                    VeterinarianId = vet.Id,
                    VeterinarianName = vet.FullName,
                    Specialty = vet.Specialty,
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    DurationMinutes = service.DurationMinutes,
                    Price = service.Price,
                    Date = targetDate.ToString("yyyy-MM-dd"),
                    WorkingHours = workingHoursText,
                    AvailableSlots = freeSlots
                });
            }

            return ServiceResult<List<AvailableVetSlotDto>>.Ok(resultList);
        }
    }
}