using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Services.Interfaces
{
    public interface IVaccineService
    {
        Task<List<VaccineRecord>> GetAllVaccinesAsync(int? petId = null);
        Task<ServiceResult<VaccineRecord>> GetVaccineByIdAsync(int vaccineId);
        Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleAsync(int petId, string userId, bool isAdmin, bool isVet);
        Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleByPetNameAsync(string petName, string ownerId);
        Task<ServiceResult<VaccineRecord>> CreateVaccineAsync(VaccineRecord record);
        Task<ServiceResult<VaccineRecord>> UpdateVaccineAsync(int vaccineId, VaccineRecord updatedData);
        Task<ServiceResult> DeleteVaccineAsync(int vaccineId);
    }
}