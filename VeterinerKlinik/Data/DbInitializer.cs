using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.MigrateAsync();

            // 1. Roller
            string[] roles = { "Admin", "Veteriner", "Uye" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Zorunlu Admin ve Örnek Kullanıcı Hesapları
            var adminUser = await EnsureUserAsync(
                userManager,
                email: "b241210020@sakarya.edu.tr",
                fullName: "Mehmet Çayan Çelebi",
                password: "sau",
                role: "Admin");

            var vetUser1 = await EnsureUserAsync(
                userManager,
                email: "ayse.yilmaz@vetklinik.com",
                fullName: "Dr. Ayşe Yılmaz",
                password: "vet123",
                role: "Veteriner");

            var vetUser2 = await EnsureUserAsync(
                userManager,
                email: "mehmet.kaya@vetklinik.com",
                fullName: "Dr. Mehmet Kaya",
                password: "vet123",
                role: "Veteriner");

            var memberUser = await EnsureUserAsync(
                userManager,
                email: "uye@vetklinik.com",
                fullName: "Zeynep Demir",
                password: "uye123",
                role: "Uye");

            // 3. Klinik Bilgisi
            if (!await context.Clinics.AnyAsync())
            {
                context.Clinics.Add(new Clinic
                {
                    Name = "Sakarya Pati Veteriner Kliniği",
                    Address = "Kemalpaşa Mah. Üniversite Cad. No: 54, Serdivan / Sakarya",
                    Phone = "0264 555 00 54",
                    OpeningTime = new TimeSpan(9, 0, 0),
                    ClosingTime = new TimeSpan(18, 0, 0)
                });
                await context.SaveChangesAsync();
            }

            // 4. Hizmetler
            if (!await context.Services.AnyAsync())
            {
                var services = new List<Service>
                {
                    new() { Name = "Genel Muayene", DurationMinutes = 30, Price = 500m },
                    new() { Name = "Aşı Uygulaması", DurationMinutes = 20, Price = 350m },
                    new() { Name = "Kısırlaştırma Operasyonu", DurationMinutes = 90, Price = 3500m },
                    new() { Name = "Diş Temizliği", DurationMinutes = 45, Price = 1200m },
                    new() { Name = "Tıraş ve Bakım", DurationMinutes = 60, Price = 750m }
                };

                context.Services.AddRange(services);
                await context.SaveChangesAsync();
            }

            var allServices = await context.Services.ToListAsync();
            var muayene = allServices.First(s => s.Name == "Genel Muayene");
            var asi = allServices.First(s => s.Name == "Aşı Uygulaması");
            var kisirlastirma = allServices.First(s => s.Name == "Kısırlaştırma Operasyonu");
            var dis = allServices.First(s => s.Name == "Diş Temizliği");
            var bakim = allServices.First(s => s.Name == "Tıraş ve Bakım");

            // 5. Veteriner Hekimler, Verdikleri Hizmetler ve Haftalık Müsaitlikler
            if (!await context.Veterinarians.AnyAsync())
            {
                var vet1 = new Veterinarian
                {
                    FullName = "Dr. Ayşe Yılmaz",
                    Specialty = "Küçük Hayvan & Dahiliye",
                    UserId = vetUser1.Id
                };

                var vet2 = new Veterinarian
                {
                    FullName = "Dr. Mehmet Kaya",
                    Specialty = "Cerrahi & Ortopedi",
                    UserId = vetUser2.Id
                };

                context.Veterinarians.AddRange(vet1, vet2);
                await context.SaveChangesAsync();

                context.VeterinarianServices.AddRange(
                    new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = muayene.Id },
                    new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = asi.Id },
                    new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = dis.Id },
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = muayene.Id },
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = kisirlastirma.Id },
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = bakim.Id }
                );

                // Dr. Ayşe Yılmaz: Pazartesi - Cuma (09:00 - 17:00)
                DayOfWeek[] weekdays =
                {
                    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                    DayOfWeek.Thursday, DayOfWeek.Friday
                };
                foreach (var day in weekdays)
                {
                    context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet1.Id,
                        DayOfWeek = day,
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(17, 0, 0)
                    });
                }

                // Dr. Mehmet Kaya: Pazartesi - Cumartesi (10:00 - 18:00)
                DayOfWeek[] vet2Days =
                {
                    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                    DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
                };
                foreach (var day in vet2Days)
                {
                    context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet2.Id,
                        DayOfWeek = day,
                        StartTime = new TimeSpan(10, 0, 0),
                        EndTime = new TimeSpan(18, 0, 0)
                    });
                }

                await context.SaveChangesAsync();
            }

            // 6. Evcil Hayvanlar ve Aşı Kayıtları
            if (!await context.Pets.AnyAsync())
            {
                var pamuk = new Pet
                {
                    Name = "Pamuk",
                    Species = "Kedi",
                    Breed = "British Shorthair",
                    BirthDate = new DateTime(2023, 5, 10),
                    WeightKg = 4.2,
                    OwnerId = memberUser.Id
                };

                var karabas = new Pet
                {
                    Name = "Karabaş",
                    Species = "Köpek",
                    Breed = "Golden Retriever",
                    BirthDate = new DateTime(2022, 3, 15),
                    WeightKg = 28.5,
                    OwnerId = memberUser.Id
                };

                context.Pets.AddRange(pamuk, karabas);
                await context.SaveChangesAsync();

                var today = DateTime.Today;
                context.VaccineRecords.AddRange(
                    new VaccineRecord
                    {
                        PetId = pamuk.Id,
                        VaccineName = "Kuduz Aşısı",
                        AdministeredDate = today.AddMonths(-6),
                        NextDueDate = today.AddMonths(6),
                        Notes = "Herhangi bir yan etki gözlenmedi."
                    },
                    new VaccineRecord
                    {
                        PetId = pamuk.Id,
                        VaccineName = "Karma Aşı (FVRCP)",
                        AdministeredDate = today.AddMonths(-11),
                        NextDueDate = today.AddMonths(1),
                        Notes = "Yıllık tekrar dozu yaklaşıyor."
                    },
                    new VaccineRecord
                    {
                        PetId = karabas.Id,
                        VaccineName = "Kuduz Aşısı",
                        AdministeredDate = today.AddMonths(-4),
                        NextDueDate = today.AddMonths(8),
                        Notes = "Sağ arka bacak deri altı uygulandı."
                    },
                    new VaccineRecord
                    {
                        PetId = karabas.Id,
                        VaccineName = "İç-Dış Parazit",
                        AdministeredDate = today.AddMonths(-2),
                        NextDueDate = today.AddMonths(1),
                        Notes = "3 ayda bir tekrarlanmalı."
                    }
                );
                await context.SaveChangesAsync();
            }

            // 7. Örnek Randevular
            if (!await context.Appointments.AnyAsync())
            {
                var vet1 = await context.Veterinarians.FirstAsync(v => v.FullName == "Dr. Ayşe Yılmaz");
                var vet2 = await context.Veterinarians.FirstAsync(v => v.FullName == "Dr. Mehmet Kaya");
                var pamuk = await context.Pets.FirstAsync(p => p.Name == "Pamuk");
                var karabas = await context.Pets.FirstAsync(p => p.Name == "Karabaş");

                var today = DateTime.Today;
                int daysUntilMonday = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
                if (daysUntilMonday == 0) daysUntilMonday = 7;

                var nextMonday = today.AddDays(daysUntilMonday);
                var nextTuesday = nextMonday.AddDays(1);
                var lastMonday = nextMonday.AddDays(-7);

                context.Appointments.AddRange(
                    new Appointment
                    {
                        PetId = pamuk.Id,
                        VeterinarianId = vet1.Id,
                        ServiceId = muayene.Id,
                        StartTime = lastMonday.AddHours(11),
                        EndTime = lastMonday.AddHours(11).AddMinutes(muayene.DurationMinutes),
                        DurationMinutesSnapshot = muayene.DurationMinutes,
                        PriceSnapshot = muayene.Price,
                        Status = AppointmentStatus.Tamamlandi,
                        ExaminationNotes = "Genel sağlık durumu iyi, ateş normal (38.4°C), tüy ve diş kontrolü temiz."
                    },
                    new Appointment
                    {
                        PetId = karabas.Id,
                        VeterinarianId = vet1.Id,
                        ServiceId = asi.Id,
                        StartTime = nextMonday.AddHours(10),
                        EndTime = nextMonday.AddHours(10).AddMinutes(asi.DurationMinutes),
                        DurationMinutesSnapshot = asi.DurationMinutes,
                        PriceSnapshot = asi.Price,
                        Status = AppointmentStatus.Onaylandi
                    },
                    new Appointment
                    {
                        PetId = pamuk.Id,
                        VeterinarianId = vet2.Id,
                        ServiceId = bakim.Id,
                        StartTime = nextTuesday.AddHours(14),
                        EndTime = nextTuesday.AddHours(14).AddMinutes(bakim.DurationMinutes),
                        DurationMinutesSnapshot = bakim.DurationMinutes,
                        PriceSnapshot = bakim.Price,
                        Status = AppointmentStatus.Bekliyor
                    }
                );

                await context.SaveChangesAsync();
            }
        }

        private static async Task<ApplicationUser> EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string fullName,
            string password,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true,
                    McpApiKey = Guid.NewGuid().ToString("N")
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new Exception($"Seed kullanıcı oluşturulamadı ({email}): {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }
    }
}