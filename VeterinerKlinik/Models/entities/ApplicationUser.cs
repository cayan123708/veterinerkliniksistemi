using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models.Entities
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(64)]
        public string McpApiKey { get; set; } = Guid.NewGuid().ToString("N");

        public Veterinarian? VeterinarianProfile { get; set; }

        public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    }
}