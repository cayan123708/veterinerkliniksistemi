using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Services.Implementations
{
    public class VaccineService : IVaccineService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPetService _petService;

        public VaccineService(ApplicationDbContext context, IPetService petService)
        {
            _context = context;
            _petService = petService;
        }

        public async Task<List<VaccineRecord>> GetAllVaccinesAsync(int? petId = null)
        {
            IQueryable<VaccineRecord> query = _context.VaccineRecords
                .AsNoTracking()
                .Include(v => v.Pet)
                    .ThenInclude(p => p.Owner);

            if (petId.HasValue)
            {
                query = query.Where(v => v.PetId == petId.Value);
            }

            return await query
                .OrderByDescending(v => v.AdministeredDate)
                .ThenBy(v => v.Pet.Name)
                .ToListAsync();
        }

        public async Task<ServiceResult<VaccineRecord>> GetVaccineByIdAsync(int vaccineId)
        {
            var record = await _context.VaccineRecords
                .AsNoTracking()
                .Include(v => v.Pet)
                    .ThenInclude(p => p.Owner)
                .FirstOrDefaultAsync(v => v.Id == vaccineId);

            if (record == null)
            {
                return ServiceResult<VaccineRecord>.Fail("Aşı kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            return ServiceResult<VaccineRecord>.Ok(record);
        }

        public async Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleAsync(
            int petId,
            string userId,
            bool isAdmin,
            bool isVet)
        {
            var pet = await _context.Pets
                .AsNoTracking()
                .Include(p => p.VaccineRecords)
                .FirstOrDefaultAsync(p => p.Id == petId);

            if (pet == null)
            {
                return ServiceResult<PetVaccineScheduleDto>.Fail("Evcil hayvan bulunamadı.", ServiceErrorType.NotFound);
            }

            // Sahiplik / IDOR kontrolü
            if (!isAdmin && !isVet && pet.OwnerId != userId)
            {
                return ServiceResult<PetVaccineScheduleDto>.Fail(
                    "Bu evcil hayvanın aşı kayıtlarına erişim yetkiniz yok.",
                    ServiceErrorType.Forbidden);
            }

            return ServiceResult<PetVaccineScheduleDto>.Ok(BuildScheduleDto(pet));
        }

        public async Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleByPetNameAsync(
            string petName,
            string ownerId)
        {
            var petResult = await _petService.GetPetByNameForOwnerAsync(petName, ownerId);
            if (!petResult.Succeeded)
            {
                return ServiceResult<PetVaccineScheduleDto>.Fail(
                    petResult.ErrorMessage ?? "Evcil hayvan bulunamadı.",
                    petResult.ErrorType);
            }

            return ServiceResult<PetVaccineScheduleDto>.Ok(BuildScheduleDto(petResult.Data!));
        }

        public async Task<ServiceResult<VaccineRecord>> CreateVaccineAsync(VaccineRecord record)
        {
            var validationError = await ValidateVaccineBusinessRulesAsync(record);
            if (validationError != null)
            {
                return ServiceResult<VaccineRecord>.Fail(validationError, ServiceErrorType.Validation);
            }

            record.VaccineName = record.VaccineName.Trim();
            record.AdministeredDate = record.AdministeredDate.Date;
            record.NextDueDate = record.NextDueDate?.Date;
            record.Notes = string.IsNullOrWhiteSpace(record.Notes) ? null : record.Notes.Trim();

            _context.VaccineRecords.Add(record);
            await _context.SaveChangesAsync();

            return ServiceResult<VaccineRecord>.Ok(record);
        }

        public async Task<ServiceResult<VaccineRecord>> UpdateVaccineAsync(int vaccineId, VaccineRecord updatedData)
        {
            var existing = await _context.VaccineRecords.FirstOrDefaultAsync(v => v.Id == vaccineId);
            if (existing == null)
            {
                return ServiceResult<VaccineRecord>.Fail("Aşı kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            var validationError = await ValidateVaccineBusinessRulesAsync(updatedData);
            if (validationError != null)
            {
                return ServiceResult<VaccineRecord>.Fail(validationError, ServiceErrorType.Validation);
            }

            existing.PetId = updatedData.PetId;
            existing.VaccineName = updatedData.VaccineName.Trim();
            existing.AdministeredDate = updatedData.AdministeredDate.Date;
            existing.NextDueDate = updatedData.NextDueDate?.Date;
            existing.Notes = string.IsNullOrWhiteSpace(updatedData.Notes) ? null : updatedData.Notes.Trim();

            await _context.SaveChangesAsync();

            return ServiceResult<VaccineRecord>.Ok(existing);
        }

        public async Task<ServiceResult> DeleteVaccineAsync(int vaccineId)
        {
            var existing = await _context.VaccineRecords.FirstOrDefaultAsync(v => v.Id == vaccineId);
            if (existing == null)
            {
                return ServiceResult.Fail("Aşı kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            _context.VaccineRecords.Remove(existing);
            await _context.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        private async Task<string?> ValidateVaccineBusinessRulesAsync(VaccineRecord record)
        {
            bool petExists = await _context.Pets.AnyAsync(p => p.Id == record.PetId);
            if (!petExists)
            {
                return "Seçilen evcil hayvan bulunamadı.";
            }

            if (string.IsNullOrWhiteSpace(record.VaccineName))
            {
                return "Aşı adı zorunludur.";
            }

            if (record.AdministeredDate.Date > DateTime.Today)
            {
                return "Yapıldığı tarih bugünden ileri bir tarih olamaz.";
            }

            if (record.NextDueDate.HasValue && record.NextDueDate.Value.Date <= record.AdministeredDate.Date)
            {
                return "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";
            }

            return null;
        }

        private static PetVaccineScheduleDto BuildScheduleDto(Pet pet)
        {
            var today = DateTime.Today;

            var past = pet.VaccineRecords
                .OrderByDescending(v => v.AdministeredDate)
                .Select(v => new VaccineRecordDto
                {
                    Id = v.Id,
                    VaccineName = v.VaccineName,
                    AdministeredDate = v.AdministeredDate.ToString("yyyy-MM-dd"),
                    NextDueDate = v.NextDueDate?.ToString("yyyy-MM-dd"),
                    Status = GetDoseStatus(v.NextDueDate, today),
                    Notes = v.Notes
                })
                .ToList();

            var upcoming = pet.VaccineRecords
                .Where(v => v.NextDueDate.HasValue)
                .OrderBy(v => v.NextDueDate)
                .Select(v => new VaccineRecordDto
                {
                    Id = v.Id,
                    VaccineName = v.VaccineName,
                    AdministeredDate = v.AdministeredDate.ToString("yyyy-MM-dd"),
                    NextDueDate = v.NextDueDate!.Value.ToString("yyyy-MM-dd"),
                    Status = GetDoseStatus(v.NextDueDate, today),
                    Notes = v.Notes
                })
                .ToList();

            return new PetVaccineScheduleDto
            {
                PetId = pet.Id,
                PetName = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                PastVaccines = past,
                UpcomingVaccines = upcoming
            };
        }

        private static string GetDoseStatus(DateTime? nextDueDate, DateTime today)
        {
            if (!nextDueDate.HasValue) return "Tek Doz";
            if (nextDueDate.Value.Date < today) return "Gecikmiş";
            if (nextDueDate.Value.Date <= today.AddDays(30)) return "Yaklaşıyor";
            return "Planlandı";
        }
    }
}