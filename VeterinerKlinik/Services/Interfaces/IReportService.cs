using VeterinerKlinik.Models.DTOs;

namespace VeterinerKlinik.Services.Interfaces
{
    public interface IReportService
    {
        Task<ServiceReportSummaryDto> GetServiceRevenueReportAsync(DateTime? startDate = null, DateTime? endDate = null);
    }
}