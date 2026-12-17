using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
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

            // 1. Sistem Rollerini Oluştur
            foreach (var rol in KlinikSabitleri.Roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Zorunlu Admin Kullanıcısını Oluştur (şifre: sau)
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
                    await userManager.AddToRoleAsync(adminUser, KlinikSabitleri.RolAdmin);
                }
            }

            // 3. Tek Klinik Kaydı Yoksa Varsayılan Kliniği Ekle
            if (!await context.Klinikler.AnyAsync())
            {
                context.Klinikler.Add(new Klinik
                {
                    Ad = KlinikSabitleri.VarsayilanKlinikAd,
                    Adres = KlinikSabitleri.VarsayilanKlinikAdres,
                    Telefon = KlinikSabitleri.VarsayilanKlinikTelefon,
                    AcilisSaati = KlinikSabitleri.VarsayilanAcilisSaati,
                    KapanisSaati = KlinikSabitleri.VarsayilanKapanisSaati
                });
                await context.SaveChangesAsync();
            }

            // 4. Temel Klinik Hizmetleri (her ortamda bulunmalıdır)
            var hizmetListesi = new (string Ad, int Sure, decimal Ucret, string Aciklama)[]
            {
                ("Genel Muayene", 30, 750m, "Kapsamlı fiziksel muayene ve genel sağlık kontrolü"),
                ("Dermatoloji Muayenesi", 30, 950m, "Deri, tüy dökülmesi, alerji ve parazit kaynaklı cilt muayenesi"),
                ("İç Hastalıkları Muayenesi", 40, 1100m, "Sindirim, solunum ve metabolik sistem muayenesi"),
                ("Cerrahi & Ortopedi Kontrolü", 45, 1400m, "Yumuşak doku, travma ve ortopedik muayene"),
                ("Diş Taşı Temizliği", 45, 1800m, "Ultrasonik dental temizlik ve ağız bakımı"),
                ("Kısırlaştırma Operasyonu", 60, 3500m, "Operasyon öncesi kontrol ve cerrahi kısırlaştırma")
            };

            bool yeniHizmet = false;
            foreach (var item in hizmetListesi)
            {
                if (!await context.Hizmetler.AnyAsync(h => h.Ad.ToLower() == item.Ad.ToLower()))
                {
                    context.Hizmetler.Add(new Hizmet
                    {
                        Ad = item.Ad,
                        SureDakika = item.Sure,
                        Ucret = item.Ucret,
                        Aciklama = item.Aciklama
                    });
                    yeniHizmet = true;
                }
            }

            if (yeniHizmet)
                await context.SaveChangesAsync();
        }
    }
}
