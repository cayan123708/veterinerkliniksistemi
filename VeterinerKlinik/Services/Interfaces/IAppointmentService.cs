using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Services.Interfaces
{
    public interface IAppointmentService
    {
        Task<List<Appointment>> GetAppointmentsForUserAsync(string userId, bool isAdmin, bool isVet);
        Task<ServiceResult<Appointment>> GetAppointmentByIdAsync(int appointmentId, string userId, bool isAdmin, bool isVet);
        Task<ServiceResult<Appointment>> CreateAppointmentAsync(
            int petId,
            int serviceId,
            int veterinarianId,
            DateTime startTime,
            string userId,
            bool isAdmin);
        Task<ServiceResult> ApproveAppointmentAsync(int appointmentId, string userId, bool isAdmin, bool isVet);
        Task<ServiceResult> RejectAppointmentAsync(int appointmentId, string userId, bool isAdmin, bool isVet);
        Task<ServiceResult> CompleteAppointmentAsync(int appointmentId, string? examinationNotes, string userId, bool isAdmin, bool isVet);
        Task<ServiceResult> UpdateExaminationNotesAsync(int appointmentId, string examinationNotes, string userId, bool isAdmin, bool isVet);
        Task<ServiceResult> CancelAppointmentAsync(int appointmentId, string userId, bool isAdmin);
        Task<ServiceResult> DeleteAppointmentAsync(int appointmentId, string userId, bool isAdmin);
    }
}