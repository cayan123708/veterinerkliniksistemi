using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Models.ViewModels;
using VeterinerKlinik.Services;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin,Veteriner")]
    public class VaccinesController : Controller
    {
        private readonly IVaccineService _vaccineService;
        private readonly ApplicationDbContext _context;

        public VaccinesController(IVaccineService vaccineService, ApplicationDbContext context)
        {
            _vaccineService = vaccineService;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? petId = null)
        {
            var records = await _vaccineService.GetAllVaccinesAsync(petId);
            ViewBag.PetFilterList = await GetPetSelectListAsync(petId);
            ViewBag.SelectedPetId = petId;
            return View(records);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? petId = null)
        {
            var model = new VaccineFormViewModel
            {
                PetId = petId ?? 0,
                AdministeredDate = DateTime.Today,
                NextDueDate = DateTime.Today.AddYears(1),
                Pets = await GetPetSelectListAsync(petId)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VaccineFormViewModel model)
        {
            if (model.NextDueDate.HasValue && model.NextDueDate.Value.Date <= model.AdministeredDate.Date)
            {
                ModelState.AddModelError(nameof(model.NextDueDate), "Bir sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                model.Pets = await GetPetSelectListAsync(model.PetId);
                return View(model);
            }

            var entity = new VaccineRecord
            {
                PetId = model.PetId,
                VaccineName = model.VaccineName,
                AdministeredDate = model.AdministeredDate,
                NextDueDate = model.NextDueDate,
                Notes = model.Notes
            };

            var result = await _vaccineService.CreateVaccineAsync(entity);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı oluşturulamadı.");
                model.Pets = await GetPetSelectListAsync(model.PetId);
                return View(model);
            }

            TempData["SuccessMessage"] = $"\"{entity.VaccineName}\" aşı kaydı eklendi.";
            return RedirectToAction(nameof(Index), new { petId = model.PetId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var result = await _vaccineService.GetVaccineByIdAsync(id);
            if (!result.Succeeded)
            {
                return NotFound();
            }

            var record = result.Data!;
            var model = new VaccineFormViewModel
            {
                Id = record.Id,
                PetId = record.PetId,
                VaccineName = record.VaccineName,
                AdministeredDate = record.AdministeredDate,
                NextDueDate = record.NextDueDate,
                Notes = record.Notes,
                Pets = await GetPetSelectListAsync(record.PetId)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VaccineFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (model.NextDueDate.HasValue && model.NextDueDate.Value.Date <= model.AdministeredDate.Date)
            {
                ModelState.AddModelError(nameof(model.NextDueDate), "Bir sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                model.Pets = await GetPetSelectListAsync(model.PetId);
                return View(model);
            }

            var updated = new VaccineRecord
            {
                PetId = model.PetId,
                VaccineName = model.VaccineName,
                AdministeredDate = model.AdministeredDate,
                NextDueDate = model.NextDueDate,
                Notes = model.Notes
            };

            var result = await _vaccineService.UpdateVaccineAsync(id, updated);
            if (!result.Succeeded)
            {
                if (result.ErrorType == ServiceErrorType.NotFound)
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı güncellenemedi.");
                model.Pets = await GetPetSelectListAsync(model.PetId);
                return View(model);
            }

            TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Index), new { petId = model.PetId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _vaccineService.GetVaccineByIdAsync(id);
            if (!result.Succeeded)
            {
                return NotFound();
            }

            return View(result.Data);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await _vaccineService.DeleteVaccineAsync(id);
            if (!result.Succeeded)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<List<SelectListItem>> GetPetSelectListAsync(int? selectedPetId)
        {
            var pets = await _context.Pets
                .AsNoTracking()
                .Include(p => p.Owner)
                .OrderBy(p => p.Name)
                .ToListAsync();

            return pets.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} ({p.Species}) — Sahibi: {p.Owner.FullName}",
                Selected = selectedPetId.HasValue && p.Id == selectedPetId.Value
            }).ToList();
        }
    }
}