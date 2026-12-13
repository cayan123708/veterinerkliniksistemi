using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.ViewModels;
using VeterinerKlinik.Services;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly IAppointmentService _appointmentService;
        private readonly IPetService _petService;
        private readonly IVetService _vetService;
        private readonly ApplicationDbContext _context;

        public AppointmentsController(
            IAppointmentService appointmentService,
            IPetService petService,
            IVetService vetService,
            ApplicationDbContext context)
        {
            _appointmentService = appointmentService;
            _petService = petService;
            _vetService = vetService;
            _context = context;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsVet => User.IsInRole("Veteriner");

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var appointments = await _appointmentService.GetAppointmentsForUserAsync(CurrentUserId, IsAdmin, IsVet);
            return View(appointments);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _appointmentService.GetAppointmentByIdAsync(id, CurrentUserId, IsAdmin, IsVet);
            if (!result.Succeeded)
            {
                return HandleErrorResult(result);
            }

            return View(result.Data);
        }

        [HttpGet]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Create(int? petId = null)
        {
            var model = new AppointmentCreateViewModel();
            if (petId.HasValue)
            {
                model.PetId = petId.Value;
            }

            await PopulateDropdownsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(model);
                return View(model);
            }

            var startTime = model.AppointmentDate.Date.Add(model.AppointmentTime);

            var result = await _appointmentService.CreateAppointmentAsync(
                model.PetId,
                model.ServiceId,
                model.VeterinarianId,
                startTime,
                CurrentUserId,
                IsAdmin);

            if (!result.Succeeded)
            {
                if (result.ErrorType == ServiceErrorType.Forbidden)
                {
                    return Forbid();
                }

                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
                await PopulateDropdownsAsync(model);
                return View(model);
            }

            var created = result.Data!;
            TempData["SuccessMessage"] =
                $"{created.Pet.Name} için {created.Veterinarian.FullName} hekimine " +
                $"{created.StartTime:dd.MM.yyyy HH:mm} - {created.EndTime:HH:mm} saatleri arasında randevu talebiniz oluşturuldu (Durum: Bekliyor).";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> GetAvailableSlots(int serviceId, DateTime date)
        {
            var result = await _vetService.GetAvailableSlotsAsync(serviceId, date);
            if (!result.Succeeded)
            {
                return BadRequest(new { message = result.ErrorMessage });
            }

            return Json(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Approve(int id, string? returnTo = null)
        {
            var result = await _appointmentService.ApproveAppointmentAsync(id, CurrentUserId, IsAdmin, IsVet);
            if (!result.Succeeded)
            {
                if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
                if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Randevu onaylandı.";
            }

            return returnTo == "Details"
                ? RedirectToAction(nameof(Details), new { id })
                : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reject(int id, string? returnTo = null)
        {
            var result = await _appointmentService.RejectAppointmentAsync(id, CurrentUserId, IsAdmin, IsVet);
            if (!result.Succeeded)
            {
                if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
                if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Randevu reddedildi.";
            }

            return returnTo == "Details"
                ? RedirectToAction(nameof(Details), new { id })
                : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Complete(int id, string? examinationNotes = null, string? returnTo = null)
        {
            var result = await _appointmentService.CompleteAppointmentAsync(id, examinationNotes, CurrentUserId, IsAdmin, IsVet);
            if (!result.Succeeded)
            {
                if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
                if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Randevu tamamlandı olarak işaretlendi.";
            }

            return returnTo == "Details"
                ? RedirectToAction(nameof(Details), new { id })
                : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> SaveExaminationNotes(ExaminationNoteViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault();

                TempData["ErrorMessage"] = firstError ?? "Muayene notu geçersiz.";
                return RedirectToAction(nameof(Details), new { id = model.AppointmentId });
            }

            var result = await _appointmentService.UpdateExaminationNotesAsync(
                model.AppointmentId,
                model.ExaminationNotes,
                CurrentUserId,
                IsAdmin,
                IsVet);

            if (!result.Succeeded)
            {
                if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
                if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Muayene notu kaydedildi.";
            }

            return RedirectToAction(nameof(Details), new { id = model.AppointmentId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _appointmentService.CancelAppointmentAsync(id, CurrentUserId, IsAdmin);
            if (!result.Succeeded)
            {
                if (result.ErrorType == ServiceErrorType.Forbidden)
                {
                    return Forbid();
                }

                TempData["ErrorMessage"] = result.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "Randevu iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _appointmentService.DeleteAppointmentAsync(id, CurrentUserId, IsAdmin);
            if (!result.Succeeded)
            {
                if (result.ErrorType == ServiceErrorType.Forbidden)
                {
                    return Forbid();
                }

                TempData["ErrorMessage"] = result.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "Randevu kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdownsAsync(AppointmentCreateViewModel model)
        {
            var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdmin);
            model.Pets = pets.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = IsAdmin
                    ? $"{p.Name} ({p.Species}) — Sahibi: {p.Owner.FullName}"
                    : $"{p.Name} ({p.Species} / {p.Breed})",
                Selected = p.Id == model.PetId
            }).ToList();

            var services = await _context.Services
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();

            model.Services = services.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} ({s.DurationMinutes} dk — {s.Price:N2} ₺)",
                Selected = s.Id == model.ServiceId
            }).ToList();

            var vets = await _vetService.GetAllVeterinariansAsync();
            model.Veterinarians = vets.Select(v => new SelectListItem
            {
                Value = v.Id.ToString(),
                Text = $"{v.FullName} — {v.Specialty}",
                Selected = v.Id == model.VeterinarianId
            }).ToList();
        }

        private IActionResult HandleErrorResult(ServiceResult result)
        {
            return result.ErrorType switch
            {
                ServiceErrorType.Forbidden => Forbid(),
                ServiceErrorType.NotFound => NotFound(),
                _ => BadRequest(result.ErrorMessage)
            };
        }
    }
}