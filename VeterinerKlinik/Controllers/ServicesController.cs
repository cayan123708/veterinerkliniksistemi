using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Models.ViewModels;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var services = await _context.Services
                .AsNoTracking()
                .Include(s => s.VeterinarianServices)
                .Include(s => s.Appointments)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(services);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new ServiceViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var trimmedName = model.Name.Trim();
            bool exists = await _context.Services.AnyAsync(s => s.Name.ToLower() == trimmedName.ToLower());
            if (exists)
            {
                ModelState.AddModelError(nameof(model.Name), "Bu isimde bir hizmet zaten kayıtlı.");
                return View(model);
            }

            var service = new Service
            {
                Name = trimmedName,
                DurationMinutes = model.DurationMinutes,
                Price = model.Price
            };

            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"\"{service.Name}\" hizmeti başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                return NotFound();
            }

            var model = new ServiceViewModel
            {
                Id = service.Id,
                Name = service.Name,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ServiceViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                return NotFound();
            }

            var trimmedName = model.Name.Trim();
            bool duplicate = await _context.Services
                .AnyAsync(s => s.Id != id && s.Name.ToLower() == trimmedName.ToLower());

            if (duplicate)
            {
                ModelState.AddModelError(nameof(model.Name), "Bu isimde başka bir hizmet zaten mevcut.");
                return View(model);
            }

            service.Name = trimmedName;
            service.DurationMinutes = model.DurationMinutes;
            service.Price = model.Price;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"\"{service.Name}\" hizmeti güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var service = await _context.Services
                .AsNoTracking()
                .Include(s => s.Appointments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
            {
                return NotFound();
            }

            return View(service);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                return NotFound();
            }

            bool hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
            if (hasAppointments)
            {
                TempData["ErrorMessage"] = $"\"{service.Name}\" hizmetine bağlı randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"\"{service.Name}\" hizmeti silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}