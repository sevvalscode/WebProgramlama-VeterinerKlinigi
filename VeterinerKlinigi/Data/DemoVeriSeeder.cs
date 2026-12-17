using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    /// <summary>
    /// Geliştirme ortamı (Development) için örnek hekim, üye, evcil hayvan, aşı ve randevu verileri.
    /// Temel roller, admin, klinik ve hizmetler DbSeeder tarafından her ortamda oluşturulur.
    /// </summary>
    public static class DemoVeriSeeder
    {
        public static async Task SeedDemoAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // 1. Rollerin varlığından emin ol
            foreach (var rol in KlinikSabitleri.Roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            var tumHizmetler = await context.Hizmetler.ToListAsync();

            // 2. Uzman Veteriner Hekimler
            var hekimTanimlari = new (string Email, string AdSoyad, string Uzmanlik, string[] HizmetAnahtarlari)[]
            {
                ("zeynep.kaya@pativet.com", "Zeynep Kaya", "Dermatoloji & Küçük Hayvan", new[] { "dermatoloji", "genel", "aşı" }),
                ("mert.demir@pativet.com", "Mert Demir", "İç Hastalıkları", new[] { "iç hastalıkları", "genel", "aşı" }),
                ("selin.arslan@pativet.com", "Selin Arslan", "Cerrahi & Ortopedi", new[] { "cerrahi", "kısırlaştırma", "diş" })
            };

            var hekimEmailleri = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var ht in hekimTanimlari)
            {
                hekimEmailleri.Add(ht.Email);
                var vetUser = await userManager.FindByEmailAsync(ht.Email);
                if (vetUser == null)
                {
                    vetUser = new ApplicationUser
                    {
                        UserName = ht.Email,
                        Email = ht.Email,
                        AdSoyad = ht.AdSoyad,
                        EmailConfirmed = true
                    };
                    await userManager.CreateAsync(vetUser, "sau");
                    await userManager.AddToRoleAsync(vetUser, KlinikSabitleri.RolVeteriner);
                }

                var vet = await context.Veterinerler.FirstOrDefaultAsync(v => v.UserId == vetUser.Id);
                if (vet == null)
                {
                    vet = new Veteriner
                    {
                        UserId = vetUser.Id,
                        UzmanlikAlani = ht.Uzmanlik,
                        MusaitlikBaslangic = new TimeSpan(9, 0, 0),
                        MusaitlikBitis = new TimeSpan(18, 0, 0)
                    };
                    context.Veterinerler.Add(vet);
                    await context.SaveChangesAsync();
                }

                foreach (var h in tumHizmetler)
                {
                    bool uygun = ht.HizmetAnahtarlari.Any(k => h.Ad.Contains(k, StringComparison.OrdinalIgnoreCase));
                    if (uygun && !await context.VeterinerHizmetler.AnyAsync(vh => vh.VeterinerId == vet.Id && vh.HizmetId == h.Id))
                    {
                        context.VeterinerHizmetler.Add(new VeterinerHizmet
                        {
                            VeterinerId = vet.Id,
                            HizmetId = h.Id
                        });
                    }
                }
            }
            await context.SaveChangesAsync();

            // 3. Örnek Üye Hesabı
            const string demoUyeEmail = "uye@pativet.com";
            var demoUye = await userManager.FindByEmailAsync(demoUyeEmail);
            if (demoUye == null)
            {
                demoUye = new ApplicationUser
                {
                    UserName = demoUyeEmail,
                    Email = demoUyeEmail,
                    AdSoyad = "Elif Yılmaz",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(demoUye, "sau");
                await userManager.AddToRoleAsync(demoUye, KlinikSabitleri.RolUye);
            }

            // 4. Mevcut Oturum Açmış Kullanıcı Dahil Tüm Hayvan Sahiplerine Evcil Hayvan + Aşı Kaydı Ekle
            var tumKullanicilar = await userManager.Users.ToListAsync();
            var hedefKullanicilar = tumKullanicilar
                .Where(u => u.Email != null && !hekimEmailleri.Contains(u.Email))
                .ToList();

            foreach (var sahip in hedefKullanicilar)
            {
                if (await context.EvcilHayvanlar.AnyAsync(h => h.SahipId == sahip.Id))
                    continue;

                var pamuk = new EvcilHayvan
                {
                    Ad = "Pamuk",
                    Tur = "Kedi",
                    Irk = "Ankara Kedisi",
                    SahipId = sahip.Id,
                    Kilo = 4.2,
                    DogumTarihi = DateTime.Today.AddYears(-2)
                };

                var karabas = new EvcilHayvan
                {
                    Ad = "Karabaş",
                    Tur = "Köpek",
                    Irk = "Golden Retriever",
                    SahipId = sahip.Id,
                    Kilo = 26.5,
                    DogumTarihi = DateTime.Today.AddYears(-3)
                };

                context.EvcilHayvanlar.AddRange(pamuk, karabas);
                await context.SaveChangesAsync();

                // Aşı Kayıtları
                var asi1 = new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    AsiAdi = "Karma Aşı (FVRCP)",
                    YapildigiTarih = DateTime.Today.AddMonths(-11),
                    SonrakiDozTarihi = DateTime.Today.AddDays(25)
                };

                var asi2 = new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = DateTime.Today.AddMonths(-4),
                    SonrakiDozTarihi = DateTime.Today.AddMonths(8)
                };

                var asi3 = new AsiKaydi
                {
                    EvcilHayvanId = karabas.Id,
                    AsiAdi = "İç-Dış Parazit Uygulaması",
                    YapildigiTarih = DateTime.Today.AddMonths(-2),
                    SonrakiDozTarihi = DateTime.Today.AddDays(15)
                };

                context.AsiKayitlari.AddRange(asi1, asi2, asi3);
                await context.SaveChangesAsync();

                // 1 Adet Geçmiş Tamamlanmış Randevu
                var ilkVet = await context.Veterinerler.FirstOrDefaultAsync();
                var genelHizmet = tumHizmetler.FirstOrDefault(h => h.Ad.Contains("Genel")) ?? tumHizmetler.FirstOrDefault();
                if (ilkVet != null && genelHizmet != null)
                {
                    var gecmisBaslangic = DateTime.Today.AddDays(-7).AddHours(11);
                    var r = new Randevu
                    {
                        EvcilHayvanId = pamuk.Id,
                        VeterinerId = ilkVet.Id,
                        HizmetId = genelHizmet.Id,
                        BaslangicZamani = gecmisBaslangic,
                        BitisZamani = gecmisBaslangic.AddMinutes(genelHizmet.SureDakika),
                        Ucret = genelHizmet.Ucret,
                        MuayeneNotu = "Genel durumu gayet iyi, tüy bakımı önerildi.",
                        Durum = RandevuDurumu.Tamamlandi
                    };
                    context.Randevular.Add(r);
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}
