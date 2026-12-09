using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Models.ViewModels
{
    public class HomeViewModel
    {
        public Clinic? Clinic { get; set; }
        public List<Service> Services { get; set; } = new();
        public List<Veterinarian> Veterinarians { get; set; } = new();
    }
}