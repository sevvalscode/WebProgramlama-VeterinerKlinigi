using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // Bekleyen migration varsa otomatik uygular
            await context.Database.MigrateAsync();

            // 1. Sistem Rollerini Oluþtur
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Zorunlu Admin Kullanýcýsýný Oluþtur (Þifre: sau)
            string adminEmail = "b241200032@sakarya.edu.tr"; 
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Sistem Yöneticisi",
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(adminUser, "sau");
                if (sonuc.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // 3. Tek Klinik Kaydý Yoksa Varsayýlan Kliniði Ekle
            if (!await context.Klinikler.AnyAsync())
            {
                context.Klinikler.Add(new Klinik
                {
                    Ad = "PatiVet Veteriner Kliniði",
                    Adres = "Serdivan / Sakarya",
                    Telefon = "0264 000 00 00",
                    AcilisSaati = new TimeSpan(9, 0, 0),
                    KapanisSaati = new TimeSpan(18, 0, 0)
                });
                await context.SaveChangesAsync();
            }
        }
    }
}
