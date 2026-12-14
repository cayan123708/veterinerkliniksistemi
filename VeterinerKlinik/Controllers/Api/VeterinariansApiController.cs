using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Services;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/veterinarians")]
    public class VeterinariansApiController : ControllerBase
    {
        private readonly IVetService _vetService;

        public VeterinariansApiController(IVetService vetService)
        {
            _vetService = vetService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<VeterinarianDto>>> GetAll()
        {
            var vets = await _vetService.GetAllVeterinariansAsync();

            var dtoList = vets.Select(v => new VeterinarianDto
            {
                Id = v.Id,
                FullName = v.FullName,
                Specialty = v.Specialty,
                Services = v.VeterinarianServices
                    .OrderBy(vs => vs.Service.Name)
                    .Select(vs => new VeterinarianServiceItemDto
                    {
                        ServiceId = vs.ServiceId,
                        ServiceName = vs.Service.Name,
                        DurationMinutes = vs.Service.DurationMinutes,
                        Price = vs.Service.Price
                    })
                    .ToList(),
                Availabilities = v.Availabilities
                    .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                    .Select(a => new VeterinarianAvailabilityDto
                    {
                        DayOfWeek = GetTurkishDayName(a.DayOfWeek),
                        StartTime = a.StartTime.ToString(@"hh\:mm"),
                        EndTime = a.EndTime.ToString(@"hh\:mm")
                    })
                    .ToList()
            }).ToList();

            return Ok(dtoList);
        }

        [HttpGet("available")]
        [AllowAnonymous]
        public async Task<ActionResult<List<AvailableVetSlotDto>>> GetAvailable(
            [FromQuery] int? serviceId,
            [FromQuery] string? date)
        {
            if (!serviceId.HasValue || serviceId.Value <= 0)
            {
                return BadRequest(new { message = "Geçerli bir serviceId parametresi gereklidir (ör. ?serviceId=1&date=2026-12-21)." });
            }

            if (string.IsNullOrWhiteSpace(date) ||
                !DateTime.TryParseExact(date.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            {
                return BadRequest(new { message = "Tarih parametresi yyyy-MM-dd formatında olmalıdır (ör. 2026-12-21)." });
            }

            var result = await _vetService.GetAvailableSlotsAsync(serviceId.Value, parsedDate);
            if (!result.Succeeded)
            {
                return result.ErrorType switch
                {
                    ServiceErrorType.NotFound => NotFound(new { message = result.ErrorMessage }),
                    _ => BadRequest(new { message = result.ErrorMessage })
                };
            }

            return Ok(result.Data);
        }

        private static string GetTurkishDayName(DayOfWeek day) => day switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            DayOfWeek.Sunday => "Pazar",
            _ => day.ToString()
        };
    }
}