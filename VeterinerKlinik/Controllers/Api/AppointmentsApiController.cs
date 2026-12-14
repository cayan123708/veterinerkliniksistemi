using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/appointments")]
    [Authorize]
    public class AppointmentsApiController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentsApiController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<AppointmentDto>> GetById(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole("Admin");
            var isVet = User.IsInRole("Veteriner");

            var result = await _appointmentService.GetAppointmentByIdAsync(id, userId, isAdmin, isVet);
            if (!result.Succeeded)
            {
                return result.ErrorType switch
                {
                    ServiceErrorType.NotFound => NotFound(new { message = result.ErrorMessage }),
                    ServiceErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.ErrorMessage }),
                    _ => BadRequest(new { message = result.ErrorMessage })
                };
            }

            return Ok(MapToDto(result.Data!));
        }

        [HttpPost]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole("Admin");

            var result = await _appointmentService.CreateAppointmentAsync(
                request.PetId,
                request.ServiceId,
                request.VeterinarianId,
                request.StartTime!.Value,
                userId,
                isAdmin);

            if (!result.Succeeded)
            {
                return result.ErrorType switch
                {
                    ServiceErrorType.NotFound => NotFound(new { message = result.ErrorMessage }),
                    ServiceErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.ErrorMessage }),
                    ServiceErrorType.Conflict => Conflict(new { message = result.ErrorMessage }),
                    _ => BadRequest(new { message = result.ErrorMessage })
                };
            }

            var dto = MapToDto(result.Data!);
            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
        }

        private static AppointmentDto MapToDto(Appointment a) => new()
        {
            Id = a.Id,
            PetId = a.PetId,
            PetName = a.Pet.Name,
            VeterinarianId = a.VeterinarianId,
            VeterinarianName = a.Veterinarian.FullName,
            ServiceId = a.ServiceId,
            ServiceName = a.Service.Name,
            StartTime = a.StartTime.ToString("yyyy-MM-ddTHH:mm"),
            EndTime = a.EndTime.ToString("yyyy-MM-ddTHH:mm"),
            DurationMinutes = a.DurationMinutesSnapshot,
            Price = a.PriceSnapshot,
            Status = a.Status.ToString(),
            ExaminationNotes = a.ExaminationNotes
        };
    }
}