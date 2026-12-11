using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    public static class DemoVeriSeeder
    {
        public static async Task SeedDemoAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // 1. Rollerin varlığından emin ol
            foreach (var rol in new[] { "Admin", "Veteriner", "Uye" })
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            // 2. Klinik Hizmetleri
            var hizmetListesi = new (string Ad, int Sure, decimal Ucret, string Aciklama)[]
            {
                ("Genel Muayene", 30, 750m, "Kapsamlı fiziksel muayene ve genel sağlık kontrolü"),
                ("Dermatoloji Muayenesi", 30, 950m, "Deri, tüy dökülmesi, alerji ve parazit kaynaklı cilt muayenesi"),
                ("İç Hastalıkları Muayenesi", 40, 1100m, "Sindirim, solunum ve metabolik sistem muayenesi"),
                ("Cerrahi & Ortopedi Kontrolü", 45, 1400m, "Yumuşak doku, travma ve ortopedik muayene"),
                ("Diş Taşı Temizliği", 45, 1800m, "Ultrasonik dental temizlik ve ağız bakımı"),
                ("Kısırlaştırma Operasyonu", 60, 3500m, "Operasyon öncesi kontrol ve cerrahi kısırlaştırma")
            };

            foreach (var item in hizmetListesi)
            {
                if (!await context.Hizmetler.AnyAsync(h => h.Ad.ToLower() == item.Ad.ToLower()))
                {
                    var h = new Hizmet { Ad = item.Ad, SureDakika = item.Sure, Ucret = item.Ucret };
                    SetProp(h, item.Aciklama, "Aciklama", "Detay");
                    context.Hizmetler.Add(h);
                }
            }
            await context.SaveChangesAsync();

            var tumHizmetler = await context.Hizmetler.ToListAsync();

            // 3. Uzman Veteriner Hekimler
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
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");
                }

                var vet = await context.Veterinerler.FirstOrDefaultAsync(v => v.UserId == vetUser.Id);
                if (vet == null)
                {
                    vet = new Veteriner
                    {
                        UserId = vetUser.Id,
                        UzmanlikAlani = ht.Uzmanlik
                    };
                    SetTimeProp(vet, new TimeSpan(9, 0, 0), "MusaitlikBaslangic");
                    SetTimeProp(vet, new TimeSpan(18, 0, 0), "MusaitlikBitis");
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

            // 4. Örnek Üye Hesabı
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
                await userManager.AddToRoleAsync(demoUye, "Uye");
            }

            // 5. Mevcut Oturum Açmış Kullanıcı Dahil Tüm Hayvan Sahiplerine Evcil Hayvan + Aşı Kaydı Ekle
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
                    SahipId = sahip.Id
                };
                SetProp(pamuk, 4.2, "Kilo");
                SetProp(pamuk, DateTime.Today.AddYears(-2), "DogumTarihi");

                var karabas = new EvcilHayvan
                {
                    Ad = "Karabaş",
                    Tur = "Köpek",
                    Irk = "Golden Retriever",
                    SahipId = sahip.Id
                };
                SetProp(karabas, 26.5, "Kilo");
                SetProp(karabas, DateTime.Today.AddYears(-3), "DogumTarihi");

                context.EvcilHayvanlar.AddRange(pamuk, karabas);
                await context.SaveChangesAsync();

                // Aşı Kayıtları
                var asi1 = new AsiKaydi { EvcilHayvanId = pamuk.Id };
                SetProp(asi1, "Karma Aşı (FVRCP)", "AsiAdi", "Ad");
                SetProp(asi1, DateTime.Today.AddMonths(-11), "YapildigiTarih", "UygulamaTarihi", "Tarih");
                SetProp(asi1, DateTime.Today.AddDays(25), "SonrakiDozTarihi", "SonrakiTarih", "SonrakiAsiTarihi");

                var asi2 = new AsiKaydi { EvcilHayvanId = pamuk.Id };
                SetProp(asi2, "Kuduz Aşısı", "AsiAdi", "Ad");
                SetProp(asi2, DateTime.Today.AddMonths(-4), "YapildigiTarih", "UygulamaTarihi", "Tarih");
                SetProp(asi2, DateTime.Today.AddMonths(8), "SonrakiDozTarihi", "SonrakiTarih", "SonrakiAsiTarihi");

                var asi3 = new AsiKaydi { EvcilHayvanId = karabas.Id };
                SetProp(asi3, "İç-Dış Parazit Uygulaması", "AsiAdi", "Ad");
                SetProp(asi3, DateTime.Today.AddMonths(-2), "YapildigiTarih", "UygulamaTarihi", "Tarih");
                SetProp(asi3, DateTime.Today.AddDays(15), "SonrakiDozTarihi", "SonrakiTarih", "SonrakiAsiTarihi");

                context.AsiKayitlari.AddRange(asi1, asi2, asi3);
                await context.SaveChangesAsync();

                // 1 Adet Geçmiş Tamamlanmış Randevu
                var ilkVet = await context.Veterinerler.FirstOrDefaultAsync();
                var genelHizmet = tumHizmetler.FirstOrDefault(h => h.Ad.Contains("Genel")) ?? tumHizmetler.First();
                if (ilkVet != null)
                {
                    var gecmisBaslangic = DateTime.Today.AddDays(-7).AddHours(11);
                    var r = new Randevu
                    {
                        EvcilHayvanId = pamuk.Id,
                        VeterinerId = ilkVet.Id,
                        HizmetId = genelHizmet.Id,
                        BaslangicZamani = gecmisBaslangic,
                        BitisZamani = gecmisBaslangic.AddMinutes(genelHizmet.SureDakika),
                        Ucret = genelHizmet.Ucret
                    };
                    SetProp(r, "Genel durumu gayet iyi, tüy bakımı önerildi.", "MuayeneNotu", "Not");
                    SetEnumProp(r, "Tamamlandi", "Durum");
                    context.Randevular.Add(r);
                    await context.SaveChangesAsync();
                }
            }
        }

        private static void SetProp(object target, object? value, params string[] names)
        {
            if (value == null) return;
            var type = target.GetType();
            foreach (var name in names)
            {
                var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop == null || !prop.CanWrite) continue;
                var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                prop.SetValue(target, Convert.ChangeType(value, targetType));
                return;
            }
        }

        private static void SetTimeProp(object target, TimeSpan ts, string name)
        {
            var prop = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop == null || !prop.CanWrite) return;
            var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            if (targetType == typeof(TimeSpan)) prop.SetValue(target, ts);
            else if (targetType == typeof(TimeOnly)) prop.SetValue(target, TimeOnly.FromTimeSpan(ts));
        }

        private static void SetEnumProp(object target, string enumName, string propName)
        {
            var prop = target.GetType().GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop == null || !prop.CanWrite || !prop.PropertyType.IsEnum) return;
            if (Enum.TryParse(prop.PropertyType, enumName, true, out var parsed))
                prop.SetValue(target, parsed);
        }
    }
}
