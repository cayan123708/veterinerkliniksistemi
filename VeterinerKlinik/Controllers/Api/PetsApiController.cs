using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models.DTOs;
using VeterinerKlinik.Services;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/pets")]
    [Authorize]
    public class PetsApiController : ControllerBase
    {
        private readonly IVaccineService _vaccineService;

        public PetsApiController(IVaccineService vaccineService)
        {
            _vaccineService = vaccineService;
        }

        [HttpGet("{petId:int}/vaccines")]
        public async Task<ActionResult<PetVaccineScheduleDto>> GetVaccines(int petId)
        {
            if (petId <= 0)
            {
                return BadRequest(new { message = "Geçerli bir evcil hayvan ID giriniz." });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole("Admin");
            var isVet = User.IsInRole("Veteriner");

            var result = await _vaccineService.GetPetVaccineScheduleAsync(petId, userId, isAdmin, isVet);
            if (!result.Succeeded)
            {
                return result.ErrorType switch
                {
                    ServiceErrorType.NotFound => NotFound(new { message = result.ErrorMessage }),
                    ServiceErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.ErrorMessage }),
                    _ => BadRequest(new { message = result.ErrorMessage })
                };
            }

            return Ok(result.Data);
        }
    }
}