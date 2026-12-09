using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Models.ViewModels;

namespace VeterinerKlinik.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new HomeViewModel
            {
                Clinic = await _context.Clinics.AsNoTracking().FirstOrDefaultAsync(),
                Services = await _context.Services
                    .AsNoTracking()
                    .OrderBy(s => s.Name)
                    .ToListAsync(),
                Veterinarians = await _context.Veterinarians
                    .AsNoTracking()
                    .Include(v => v.VeterinarianServices)
                        .ThenInclude(vs => vs.Service)
                    .OrderBy(v => v.FullName)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}