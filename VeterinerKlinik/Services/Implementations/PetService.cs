using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Services.Implementations
{
    public class PetService : IPetService
    {
        private readonly ApplicationDbContext _context;

        public PetService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Pet>> GetPetsForUserAsync(string userId, bool isAdmin)
        {
            IQueryable<Pet> query = _context.Pets
                .AsNoTracking()
                .Include(p => p.Owner)
                .Include(p => p.VaccineRecords)
                .Include(p => p.Appointments);

            if (!isAdmin)
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            return await query
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<ServiceResult<Pet>> GetPetByIdAsync(int petId, string userId, bool isAdmin, bool includeHistory = false)
        {
            IQueryable<Pet> query = _context.Pets.AsNoTracking().Include(p => p.Owner);

            if (includeHistory)
            {
                query = query
                    .Include(p => p.VaccineRecords)
                    .Include(p => p.Appointments)
                        .ThenInclude(a => a.Service)
                    .Include(p => p.Appointments)
                        .ThenInclude(a => a.Veterinarian);
            }

            var pet = await query.FirstOrDefaultAsync(p => p.Id == petId);
            if (pet == null)
            {
                return ServiceResult<Pet>.Fail("Evcil hayvan kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            // IDOR koruması: Kayıt mevcut ancak giriş yapan üyeye ait değilse erişimi reddet
            if (!isAdmin && pet.OwnerId != userId)
            {
                return ServiceResult<Pet>.Fail("Bu evcil hayvan kaydına erişim yetkiniz yok.", ServiceErrorType.Forbidden);
            }

            return ServiceResult<Pet>.Ok(pet);
        }

        public async Task<ServiceResult<Pet>> GetPetByNameForOwnerAsync(string petName, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(petName))
            {
                return ServiceResult<Pet>.Fail("Evcil hayvan adı boş olamaz.", ServiceErrorType.Validation);
            }

            var ownerPets = await _context.Pets
                .AsNoTracking()
                .Include(p => p.VaccineRecords)
                .Where(p => p.OwnerId == ownerId)
                .ToListAsync();

            var trCulture = new CultureInfo("tr-TR");
            var normalizedInput = petName.Trim();

            var match = ownerPets.FirstOrDefault(p =>
                string.Equals(p.Name.Trim(), normalizedInput, StringComparison.OrdinalIgnoreCase) ||
                string.Compare(p.Name.Trim(), normalizedInput, trCulture, CompareOptions.IgnoreCase) == 0);

            if (match == null)
            {
                return ServiceResult<Pet>.Fail($"Hesabınıza kayıtlı \"{normalizedInput}\" adında bir evcil hayvan bulunamadı.", ServiceErrorType.NotFound);
            }

            return ServiceResult<Pet>.Ok(match);
        }

        public async Task<ServiceResult<Pet>> CreatePetAsync(Pet pet, string ownerId)
        {
            var validationError = ValidatePetBusinessRules(pet);
            if (validationError != null)
            {
                return ServiceResult<Pet>.Fail(validationError, ServiceErrorType.Validation);
            }

            // Sahiplik her zaman sunucuda oturum açmış kullanıcıdan atanır
            pet.OwnerId = ownerId;
            pet.Name = pet.Name.Trim();
            pet.Species = pet.Species.Trim();
            pet.Breed = pet.Breed.Trim();
            pet.BirthDate = pet.BirthDate.Date;

            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();

            return ServiceResult<Pet>.Ok(pet);
        }

        public async Task<ServiceResult<Pet>> UpdatePetAsync(int petId, Pet updatedData, string userId, bool isAdmin)
        {
            var existing = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId);
            if (existing == null)
            {
                return ServiceResult<Pet>.Fail("Evcil hayvan kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && existing.OwnerId != userId)
            {
                return ServiceResult<Pet>.Fail("Bu evcil hayvan kaydını düzenleme yetkiniz yok.", ServiceErrorType.Forbidden);
            }

            var validationError = ValidatePetBusinessRules(updatedData);
            if (validationError != null)
            {
                return ServiceResult<Pet>.Fail(validationError, ServiceErrorType.Validation);
            }

            existing.Name = updatedData.Name.Trim();
            existing.Species = updatedData.Species.Trim();
            existing.Breed = updatedData.Breed.Trim();
            existing.BirthDate = updatedData.BirthDate.Date;
            existing.WeightKg = updatedData.WeightKg;
            existing.PhotoPath = updatedData.PhotoPath;

            await _context.SaveChangesAsync();

            return ServiceResult<Pet>.Ok(existing);
        }

        public async Task<ServiceResult<string?>> DeletePetAsync(int petId, string userId, bool isAdmin)
        {
            var existing = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId);
            if (existing == null)
            {
                return ServiceResult<string?>.Fail("Evcil hayvan kaydı bulunamadı.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && existing.OwnerId != userId)
            {
                return ServiceResult<string?>.Fail("Bu evcil hayvan kaydını silme yetkiniz yok.", ServiceErrorType.Forbidden);
            }

            var oldPhotoPath = existing.PhotoPath;

            _context.Pets.Remove(existing);
            await _context.SaveChangesAsync();

            return ServiceResult<string?>.Ok(oldPhotoPath);
        }

        private static string? ValidatePetBusinessRules(Pet pet)
        {
            if (pet.BirthDate.Date > DateTime.Today)
            {
                return "Doğum tarihi bugünden ileri bir tarih olamaz.";
            }

            if (pet.BirthDate.Date < DateTime.Today.AddYears(-50))
            {
                return "Geçerli bir doğum tarihi giriniz.";
            }

            if (pet.WeightKg < 0.1 || pet.WeightKg > 200)
            {
                return "Kilo değeri 0,1 ile 200 kg arasında olmalıdır.";
            }

            return null;
        }
    }
}