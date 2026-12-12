using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Services.Interfaces
{
    public interface IVetService
    {
        Task<List<Veterinarian>> GetAllVeterinariansAsync();
        Task<List<Veterinarian>> GetVeterinariansByServiceAsync(int serviceId);
        Task<ServiceResult<List<AvailableVetSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateTime date);
    }
}