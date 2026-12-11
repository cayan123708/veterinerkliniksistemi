using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Services.Interfaces
{
    public interface IPetService
    {
        Task<List<Pet>> GetPetsForUserAsync(string userId, bool isAdmin);
        Task<ServiceResult<Pet>> GetPetByIdAsync(int petId, string userId, bool isAdmin, bool includeHistory = false);
        Task<ServiceResult<Pet>> GetPetByNameForOwnerAsync(string petName, string ownerId);
        Task<ServiceResult<Pet>> CreatePetAsync(Pet pet, string ownerId);
        Task<ServiceResult<Pet>> UpdatePetAsync(int petId, Pet updatedData, string userId, bool isAdmin);
        Task<ServiceResult<string?>> DeletePetAsync(int petId, string userId, bool isAdmin);
    }
}