using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Models.ViewModels;
using VeterinerKlinik.Services;
using VeterinerKlinik.Services.Interfaces;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Uye,Admin")]
    public class PetsController : Controller
    {
        private readonly IPetService _petService;
        private readonly IWebHostEnvironment _environment;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg", "image/png", "image/webp"
        };

        private const long MaxPhotoSizeBytes = 2 * 1024 * 1024; // 2 MB

        public PetsController(IPetService petService, IWebHostEnvironment environment)
        {
            _petService = petService;
            _environment = environment;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsAdmin => User.IsInRole("Admin");

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdmin);
            return View(pets);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _petService.GetPetByIdAsync(id, CurrentUserId, IsAdmin, includeHistory: true);
            if (!result.Succeeded)
            {
                return HandleErrorResult(result);
            }

            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new PetFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetFormViewModel model)
        {
            ValidatePhotoFile(model.PhotoFile);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string? savedPhotoPath = null;
            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                savedPhotoPath = await SavePhotoAsync(model.PhotoFile);
            }

            var pet = new Pet
            {
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                BirthDate = model.BirthDate,
                WeightKg = model.WeightKg,
                PhotoPath = savedPhotoPath
            };

            var createResult = await _petService.CreatePetAsync(pet, CurrentUserId);
            if (!createResult.Succeeded)
            {
                DeletePhysicalPhoto(savedPhotoPath);
                ModelState.AddModelError(string.Empty, createResult.ErrorMessage ?? "Kayıt oluşturulamadı.");
                return View(model);
            }

            TempData["SuccessMessage"] = $"\"{pet.Name}\" başarıyla kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var result = await _petService.GetPetByIdAsync(id, CurrentUserId, IsAdmin);
            if (!result.Succeeded)
            {
                return HandleErrorResult(result);
            }

            var pet = result.Data!;
            var model = new PetFormViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                BirthDate = pet.BirthDate,
                WeightKg = pet.WeightKg,
                ExistingPhotoPath = pet.PhotoPath
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PetFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            // Önce sahiplik/IDOR doğrulaması yapılır (yetkisiz kullanıcı diske dosya yazamaz)
            var accessCheck = await _petService.GetPetByIdAsync(id, CurrentUserId, IsAdmin);
            if (!accessCheck.Succeeded)
            {
                return HandleErrorResult(accessCheck);
            }

            var currentPet = accessCheck.Data!;
            model.ExistingPhotoPath = currentPet.PhotoPath;

            ValidatePhotoFile(model.PhotoFile);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string? finalPhotoPath = currentPet.PhotoPath;
            string? newlyUploadedPath = null;
            string? photoToDeleteAfterSave = null;

            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                newlyUploadedPath = await SavePhotoAsync(model.PhotoFile);
                photoToDeleteAfterSave = currentPet.PhotoPath;
                finalPhotoPath = newlyUploadedPath;
            }
            else if (model.RemovePhoto && !string.IsNullOrWhiteSpace(currentPet.PhotoPath))
            {
                photoToDeleteAfterSave = currentPet.PhotoPath;
                finalPhotoPath = null;
            }

            var updatedData = new Pet
            {
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                BirthDate = model.BirthDate,
                WeightKg = model.WeightKg,
                PhotoPath = finalPhotoPath
            };

            var updateResult = await _petService.UpdatePetAsync(id, updatedData, CurrentUserId, IsAdmin);
            if (!updateResult.Succeeded)
            {
                DeletePhysicalPhoto(newlyUploadedPath);

                if (updateResult.ErrorType == ServiceErrorType.Validation)
                {
                    ModelState.AddModelError(string.Empty, updateResult.ErrorMessage ?? "Güncelleme başarısız.");
                    return View(model);
                }

                return HandleErrorResult(updateResult);
            }

            if (photoToDeleteAfterSave != null)
            {
                DeletePhysicalPhoto(photoToDeleteAfterSave);
            }

            TempData["SuccessMessage"] = $"\"{updatedData.Name}\" bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _petService.GetPetByIdAsync(id, CurrentUserId, IsAdmin, includeHistory: true);
            if (!result.Succeeded)
            {
                return HandleErrorResult(result);
            }

            return View(result.Data);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await _petService.DeletePetAsync(id, CurrentUserId, IsAdmin);
            if (!result.Succeeded)
            {
                return HandleErrorResult(result);
            }

            DeletePhysicalPhoto(result.Data);

            TempData["SuccessMessage"] = "Evcil hayvan kaydı silindi.";
            return RedirectToAction(nameof(Index));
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

        private void ValidatePhotoFile(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return;
            }

            if (file.Length > MaxPhotoSizeBytes)
            {
                ModelState.AddModelError(nameof(PetFormViewModel.PhotoFile), "Fotoğraf boyutu en fazla 2 MB olabilir.");
            }

            var ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            {
                ModelState.AddModelError(nameof(PetFormViewModel.PhotoFile), "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");
            }

            if (string.IsNullOrWhiteSpace(file.ContentType) || !AllowedContentTypes.Contains(file.ContentType))
            {
                ModelState.AddModelError(nameof(PetFormViewModel.PhotoFile), "Geçersiz görsel dosya türü.");
            }
        }

        private async Task<string> SavePhotoAsync(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "pets");
            Directory.CreateDirectory(uploadsFolder);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var safeFileName = $"{Guid.NewGuid():N}{ext}";
            var physicalPath = Path.Combine(uploadsFolder, safeFileName);

            using (var stream = new FileStream(physicalPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/pets/{safeFileName}";
        }

        private void DeletePhysicalPhoto(string? photoPath)
        {
            if (string.IsNullOrWhiteSpace(photoPath) ||
                !photoPath.StartsWith("/uploads/pets/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fileName = Path.GetFileName(photoPath);
            var fullPath = Path.Combine(_environment.WebRootPath, "uploads", "pets", fileName);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }
    }
}