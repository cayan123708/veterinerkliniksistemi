using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Services.Implementations
{
    public class ReportService : IReportService
    {
        private readonly ApplicationDbContext _context;

        public ReportService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceReportSummaryDto> GetServiceRevenueReportAsync(
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            IQueryable<Appointment> query = _context.Appointments.AsNoTracking();

            if (startDate.HasValue)
            {
                var from = startDate.Value.Date;
                query = query.Where(a => a.StartTime >= from);
            }

            if (endDate.HasValue)
            {
                var toExclusive = endDate.Value.Date.AddDays(1);
                query = query.Where(a => a.StartTime < toExclusive);
            }

            var appointmentRows = await query
                .Select(a => new
                {
                    a.ServiceId,
                    ServiceName = a.Service.Name,
                    a.Status,
                    a.PriceSnapshot
                })
                .ToListAsync();

            var groupedServices = appointmentRows
                .GroupBy(r => new { r.ServiceId, r.ServiceName })
                .Select(g =>
                {
                    var activeRows = g
                        .Where(x => x.Status != AppointmentStatus.Reddedildi
                                    && x.Status != AppointmentStatus.IptalEdildi)
                        .ToList();

                    var completedRows = g
                        .Where(x => x.Status == AppointmentStatus.Tamamlandi)
                        .ToList();

                    return new ServiceReportItemDto
                    {
                        ServiceId = g.Key.ServiceId,
                        ServiceName = g.Key.ServiceName,
                        TotalAppointments = g.Count(),
                        ActiveAppointments = activeRows.Count,
                        CompletedAppointments = completedRows.Count,
                        CancelledOrRejectedAppointments = g.Count() - activeRows.Count,
                        CompletedRevenue = completedRows.Sum(x => x.PriceSnapshot),
                        ActiveRevenue = activeRows.Sum(x => x.PriceSnapshot)
                    };
                })
                .OrderByDescending(x => x.ActiveRevenue)
                .ThenBy(x => x.ServiceName)
                .ToList();

            return new ServiceReportSummaryDto
            {
                StartDate = startDate?.ToString("yyyy-MM-dd"),
                EndDate = endDate?.ToString("yyyy-MM-dd"),
                GrandTotalAppointments = groupedServices.Sum(s => s.TotalAppointments),
                GrandTotalActiveAppointments = groupedServices.Sum(s => s.ActiveAppointments),
                GrandTotalCompletedAppointments = groupedServices.Sum(s => s.CompletedAppointments),
                GrandTotalCompletedRevenue = groupedServices.Sum(s => s.CompletedRevenue),
                GrandTotalActiveRevenue = groupedServices.Sum(s => s.ActiveRevenue),
                Services = groupedServices
            };
        }
    }
}