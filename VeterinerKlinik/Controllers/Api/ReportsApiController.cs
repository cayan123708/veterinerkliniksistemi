using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/reports")]
    [Authorize(Roles = "Admin")]
    public class ReportsApiController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportsApiController(IReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpGet("services")]
        public async Task<ActionResult<ServiceReportSummaryDto>> GetServicesReport(
            [FromQuery] string? startDate = null,
            [FromQuery] string? endDate = null)
        {
            DateTime? parsedStart = null;
            DateTime? parsedEnd = null;

            if (!string.IsNullOrWhiteSpace(startDate))
            {
                if (!DateTime.TryParseExact(startDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var s))
                {
                    return BadRequest(new { message = "startDate parametresi yyyy-MM-dd formatında olmalıdır." });
                }
                parsedStart = s;
            }

            if (!string.IsNullOrWhiteSpace(endDate))
            {
                if (!DateTime.TryParseExact(endDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var e))
                {
                    return BadRequest(new { message = "endDate parametresi yyyy-MM-dd formatında olmalıdır." });
                }
                parsedEnd = e;
            }

            if (parsedStart.HasValue && parsedEnd.HasValue && parsedStart.Value > parsedEnd.Value)
            {
                return BadRequest(new { message = "Başlangıç tarihi, bitiş tarihinden sonra olamaz." });
            }

            var report = await _reportService.GetServiceRevenueReportAsync(parsedStart, parsedEnd);
            return Ok(report);
        }
    }
}