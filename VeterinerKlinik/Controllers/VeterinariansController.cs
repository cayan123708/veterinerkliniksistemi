using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Models.ViewModels;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinariansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly (DayOfWeek Day, string Name)[] OrderedDays =
        {
            (DayOfWeek.Monday, "Pazartesi"),
            (DayOfWeek.Tuesday, "Salı"),
            (DayOfWeek.Wednesday, "Çarşamba"),
            (DayOfWeek.Thursday, "Perşembe"),
            (DayOfWeek.Friday, "Cuma"),
            (DayOfWeek.Saturday, "Cumartesi"),
            (DayOfWeek.Sunday, "Pazar")
        };

        public VeterinariansController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var vets = await _context.Veterinarians
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            return View(vets);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var vet = await _context.Veterinarians
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            return View(vet);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new VeterinarianFormViewModel
            {
                Availabilities = BuildDefaultAvailabilities()
            };

            await PopulateFormOptionsAsync(model, currentVetId: null);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinarianFormViewModel model)
        {
            ValidateServicesAndAvailabilities(model);

            bool creatingNewAccount = !string.IsNullOrWhiteSpace(model.NewUserEmail);
            if (creatingNewAccount && string.IsNullOrWhiteSpace(model.NewUserPassword))
            {
                ModelState.AddModelError(nameof(model.NewUserPassword), "Yeni hesap oluşturmak için şifre girmeniz gerekir.");
            }

            string? normalizedUserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId;

            if (!creatingNewAccount && normalizedUserId != null)
            {
                bool userAlreadyLinked = await _context.Veterinarians.AnyAsync(v => v.UserId == normalizedUserId);
                if (userAlreadyLinked)
                {
                    ModelState.AddModelError(nameof(model.UserId), "Seçilen kullanıcı hesabı başka bir hekime bağlı.");
                }
            }

            if (creatingNewAccount)
            {
                var existingUser = await _userManager.FindByEmailAsync(model.NewUserEmail!.Trim());
                if (existingUser != null)
                {
                    ModelState.AddModelError(nameof(model.NewUserEmail), "Bu e-posta adresiyle zaten bir kullanıcı mevcut.");
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateFormOptionsAsync(model, currentVetId: null);
                return View(model);
            }

            string? finalUserId = normalizedUserId;
            if (creatingNewAccount)
            {
                var newUser = new ApplicationUser
                {
                    UserName = model.NewUserEmail!.Trim(),
                    Email = model.NewUserEmail.Trim(),
                    FullName = model.FullName.Trim(),
                    EmailConfirmed = true,
                    McpApiKey = Guid.NewGuid().ToString("N")
                };

                var createUserResult = await _userManager.CreateAsync(newUser, model.NewUserPassword!);
                if (!createUserResult.Succeeded)
                {
                    foreach (var err in createUserResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, err.Description);
                    }
                    await PopulateFormOptionsAsync(model, currentVetId: null);
                    return View(model);
                }

                await _userManager.AddToRoleAsync(newUser, "Veteriner");
                finalUserId = newUser.Id;
            }

            var vet = new Veterinarian
            {
                FullName = model.FullName.Trim(),
                Specialty = model.Specialty.Trim(),
                UserId = finalUserId
            };

            foreach (var serviceId in model.SelectedServiceIds.Distinct())
            {
                vet.VeterinarianServices.Add(new VeterinarianService
                {
                    ServiceId = serviceId
                });
            }

            foreach (var day in model.Availabilities.Where(a => a.IsAvailable))
            {
                vet.Availabilities.Add(new VeterinarianAvailability
                {
                    DayOfWeek = day.DayOfWeek,
                    StartTime = day.StartTime,
                    EndTime = day.EndTime
                });
            }

            _context.Veterinarians.Add(vet);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"\"{vet.FullName}\" başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vet = await _context.Veterinarians
                .Include(v => v.VeterinarianServices)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            var model = new VeterinarianFormViewModel
            {
                Id = vet.Id,
                FullName = vet.FullName,
                Specialty = vet.Specialty,
                UserId = vet.UserId,
                SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList(),
                Availabilities = BuildAvailabilitiesFromEntity(vet.Availabilities)
            };

            await PopulateFormOptionsAsync(model, currentVetId: vet.Id);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            ValidateServicesAndAvailabilities(model);

            string? normalizedUserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId;
            bool resettingPassword = !string.IsNullOrWhiteSpace(model.ResetPassword);

            if (resettingPassword && normalizedUserId == null)
            {
                ModelState.AddModelError(nameof(model.ResetPassword), "Şifre sıfırlayabilmek için hekime bağlı bir kullanıcı hesabı seçili olmalıdır.");
            }

            if (normalizedUserId != null)
            {
                bool userLinkedElsewhere = await _context.Veterinarians
                    .AnyAsync(v => v.Id != id && v.UserId == normalizedUserId);

                if (userLinkedElsewhere)
                {
                    ModelState.AddModelError(nameof(model.UserId), "Seçilen kullanıcı hesabı başka bir hekime bağlı.");
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateFormOptionsAsync(model, currentVetId: id);
                return View(model);
            }

            var vet = await _context.Veterinarians
                .Include(v => v.VeterinarianServices)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            // Şifre sıfırlama istendiyse önce Identity üzerinden uygula
            bool passwordWasReset = false;
            if (resettingPassword && normalizedUserId != null)
            {
                var targetUser = await _userManager.FindByIdAsync(normalizedUserId);
                if (targetUser == null)
                {
                    ModelState.AddModelError(nameof(model.UserId), "Seçilen kullanıcı hesabı bulunamadı.");
                    await PopulateFormOptionsAsync(model, currentVetId: id);
                    return View(model);
                }

                var resetToken = await _userManager.GeneratePasswordResetTokenAsync(targetUser);
                var resetResult = await _userManager.ResetPasswordAsync(targetUser, resetToken, model.ResetPassword!.Trim());
                if (!resetResult.Succeeded)
                {
                    foreach (var err in resetResult.Errors)
                    {
                        ModelState.AddModelError(nameof(model.ResetPassword), err.Description);
                    }
                    await PopulateFormOptionsAsync(model, currentVetId: id);
                    return View(model);
                }

                passwordWasReset = true;
            }

            vet.FullName = model.FullName.Trim();
            vet.Specialty = model.Specialty.Trim();
            vet.UserId = normalizedUserId;

            // Verebildiği hizmetleri güncelle
            _context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);
            foreach (var serviceId in model.SelectedServiceIds.Distinct())
            {
                _context.VeterinarianServices.Add(new VeterinarianService
                {
                    VeterinarianId = vet.Id,
                    ServiceId = serviceId
                });
            }

            // Haftalık müsaitlikleri güncelle
            _context.VeterinarianAvailabilities.RemoveRange(vet.Availabilities);
            foreach (var day in model.Availabilities.Where(a => a.IsAvailable))
            {
                _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vet.Id,
                    DayOfWeek = day.DayOfWeek,
                    StartTime = day.StartTime,
                    EndTime = day.EndTime
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = passwordWasReset
                ? $"\"{vet.FullName}\" bilgileri güncellendi ve bağlı hesabın şifresi sıfırlandı."
                : $"\"{vet.FullName}\" bilgileri güncellendi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var vet = await _context.Veterinarians
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Appointments)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            return View(vet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var vet = await _context.Veterinarians.FindAsync(id);
            if (vet == null)
            {
                return NotFound();
            }

            bool hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
            if (hasAppointments)
            {
                TempData["ErrorMessage"] = $"\"{vet.FullName}\" hekimine bağlı randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Veterinarians.Remove(vet);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"\"{vet.FullName}\" kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private void ValidateServicesAndAvailabilities(VeterinarianFormViewModel model)
        {
            if (model.SelectedServiceIds == null || model.SelectedServiceIds.Count == 0)
            {
                ModelState.AddModelError(nameof(model.SelectedServiceIds), "Hekim için en az bir hizmet seçmelisiniz.");
            }

            if (model.Availabilities == null || !model.Availabilities.Any(a => a.IsAvailable))
            {
                ModelState.AddModelError(string.Empty, "Hekim için en az bir çalışma günü seçmelisiniz.");
                return;
            }

            foreach (var day in model.Availabilities.Where(a => a.IsAvailable))
            {
                if (day.StartTime >= day.EndTime)
                {
                    ModelState.AddModelError(string.Empty, $"{day.DayName} günü için bitiş saati, başlangıç saatinden sonra olmalıdır.");
                }
            }
        }

        private async Task PopulateFormOptionsAsync(VeterinarianFormViewModel model, int? currentVetId)
        {
            model.AvailableServices = await _context.Services
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new ServiceOption
                {
                    Id = s.Id,
                    Name = s.Name,
                    DurationMinutes = s.DurationMinutes,
                    Price = s.Price
                })
                .ToListAsync();

            var vetUsers = await _userManager.GetUsersInRoleAsync("Veteriner");
            var linkedUserIds = await _context.Veterinarians
                .Where(v => v.UserId != null && v.Id != currentVetId)
                .Select(v => v.UserId!)
                .ToListAsync();

            model.AvailableUsers = vetUsers
                .Where(u => !linkedUserIds.Contains(u.Id))
                .OrderBy(u => u.Email)
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = $"{u.FullName} ({u.Email})",
                    Selected = u.Id == model.UserId
                })
                .ToList();
        }

        private static List<DayAvailabilityInput> BuildDefaultAvailabilities()
        {
            return OrderedDays.Select(d => new DayAvailabilityInput
            {
                DayOfWeek = d.Day,
                DayName = d.Name,
                IsAvailable = d.Day != DayOfWeek.Saturday && d.Day != DayOfWeek.Sunday,
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(17, 0, 0)
            }).ToList();
        }

        private static List<DayAvailabilityInput> BuildAvailabilitiesFromEntity(ICollection<VeterinarianAvailability> existing)
        {
            return OrderedDays.Select(d =>
            {
                var match = existing.FirstOrDefault(a => a.DayOfWeek == d.Day);
                return new DayAvailabilityInput
                {
                    DayOfWeek = d.Day,
                    DayName = d.Name,
                    IsAvailable = match != null,
                    StartTime = match?.StartTime ?? new TimeSpan(9, 0, 0),
                    EndTime = match?.EndTime ?? new TimeSpan(17, 0, 0)
                };
            }).ToList();
        }
    }
}