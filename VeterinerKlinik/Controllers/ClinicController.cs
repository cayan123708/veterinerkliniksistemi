using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Models.ViewModels;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClinicController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClinicController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var clinic = await _context.Clinics.FirstOrDefaultAsync();
            if (clinic == null)
            {
                return View(new ClinicViewModel
                {
                    OpeningTime = new TimeSpan(9, 0, 0),
                    ClosingTime = new TimeSpan(18, 0, 0)
                });
            }

            var model = new ClinicViewModel
            {
                Id = clinic.Id,
                Name = clinic.Name,
                Address = clinic.Address,
                Phone = clinic.Phone,
                OpeningTime = clinic.OpeningTime,
                ClosingTime = clinic.ClosingTime
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ClinicViewModel model)
        {
            if (model.OpeningTime >= model.ClosingTime)
            {
                ModelState.AddModelError(nameof(model.ClosingTime), "Kapanış saati, açılış saatinden sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var clinic = await _context.Clinics.FirstOrDefaultAsync();
            if (clinic == null)
            {
                clinic = new Clinic();
                _context.Clinics.Add(clinic);
            }

            clinic.Name = model.Name.Trim();
            clinic.Address = model.Address.Trim();
            clinic.Phone = model.Phone.Trim();
            clinic.OpeningTime = model.OpeningTime;
            clinic.ClosingTime = model.ClosingTime;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Klinik bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Edit));
        }
    }
}