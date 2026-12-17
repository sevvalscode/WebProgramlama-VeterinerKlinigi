using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Services
{
    public class RandevuServisi : IRandevuServisi
    {
        private readonly AppDbContext _context;
        private readonly IKlinikServisi _klinikServisi;
        private readonly UserManager<ApplicationUser> _userManager;

        public RandevuServisi(AppDbContext context, IKlinikServisi klinikServisi, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _klinikServisi = klinikServisi;
            _userManager = userManager;
        }

        public async Task<List<Randevu>> GetGorunumAsync(string userId, bool isAdmin, RandevuDurumu? durum)
        {
            var sorgu = _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .AsQueryable();

            if (!isAdmin)
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId);
            }

            if (durum.HasValue)
            {
                sorgu = sorgu.Where(r => r.Durum == durum.Value);
            }

            return await sorgu
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();
        }

        public async Task<IslemSonucu> OlusturAsync(RandevuOlusturViewModel model, string currentUserId, bool isAdmin)
        {
            if (isAdmin && model.YeniHastaKaydi)
            {
                return await AdminYeniHastaRandevuOlusturAsync(model, currentUserId);
            }

            var hatalar = new List<AlanHatasi>();
            if (!TimeSpan.TryParse(model.SecilenSaat, out var saat))
            {
                hatalar.Add(new AlanHatasi { Alan = "SecilenSaat", Mesaj = "Lütfen müsait bir saat dilimi seçiniz." });
            }

            if (hatalar.Any())
                return new IslemSonucu { Basarili = false, AlanHatalari = hatalar };

            string hedefSahipId = currentUserId;
            if (isAdmin)
            {
                var hayvan = await _context.EvcilHayvanlar.AsNoTracking()
                    .FirstOrDefaultAsync(h => h.Id == model.EvcilHayvanId);
                if (hayvan != null)
                    hedefSahipId = hayvan.SahipId;
            }

            var baslangicZamani = model.Tarih.Date.Add(saat);
            var sonuc = await _klinikServisi.RandevuOlusturAsync(
                hedefSahipId,
                model.EvcilHayvanId,
                model.VeterinerId,
                model.HizmetId,
                baslangicZamani);

            if (sonuc.Basarili)
                return IslemSonucu.BasariliSonuc(sonuc.Mesaj);

            return new IslemSonucu
            {
                Basarili = false,
                Mesaj = sonuc.Mesaj,
                AlanHatalari = new List<AlanHatasi> { new() { Alan = string.Empty, Mesaj = sonuc.Mesaj } }
            };
        }

        public async Task<IslemSonucu> IptalEtAsync(int randevuId, string userId, bool isAdmin)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
                return new IslemSonucu { Bulunamadi = true };

            if (!isAdmin && randevu.EvcilHayvan?.SahipId != userId)
                return new IslemSonucu { Yetkisiz = true };

            if (randevu.Durum == RandevuDurumu.Tamamlandi ||
                randevu.Durum == RandevuDurumu.Reddedildi ||
                randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                return new IslemSonucu
                {
                    Basarili = false,
                    Mesaj = "Tamamlanmış, reddedilmiş veya zaten iptal edilmiş randevular değiştirilemez."
                };
            }

            if (randevu.BaslangicZamani <= DateTime.Now)
            {
                return new IslemSonucu
                {
                    Basarili = false,
                    Mesaj = "Başlangıç saati geçmiş randevular iptal edilemez."
                };
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();

            return IslemSonucu.BasariliSonuc("Randevunuz iptal edildi ve ilgili saat dilimi yeniden boşa çıkarıldı.");
        }

        public async Task<HekimPaneliVerisi> GetHekimPaneliAsync(int? veterinerId, bool isAdmin, RandevuDurumu? durum, DateTime? tarih)
        {
            var temelSorgu = _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .AsQueryable();

            if (!isAdmin && veterinerId.HasValue)
            {
                temelSorgu = temelSorgu.Where(r => r.VeterinerId == veterinerId.Value);
            }

            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);

            var veri = new HekimPaneliVerisi
            {
                BugunSayisi = await temelSorgu.CountAsync(r =>
                    r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin &&
                    r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi),
                BekleyenSayisi = await temelSorgu.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
                OnayliSayisi = await temelSorgu.CountAsync(r => r.Durum == RandevuDurumu.Onaylandi),
                TamamlananSayisi = await temelSorgu.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi)
            };

            var filtreliSorgu = temelSorgu;
            if (durum.HasValue)
                filtreliSorgu = filtreliSorgu.Where(r => r.Durum == durum.Value);

            if (tarih.HasValue)
            {
                var secilen = tarih.Value.Date;
                var ertesi = secilen.AddDays(1);
                filtreliSorgu = filtreliSorgu.Where(r => r.BaslangicZamani >= secilen && r.BaslangicZamani < ertesi);
            }

            veri.Randevular = await filtreliSorgu
                .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : (r.Durum == RandevuDurumu.Onaylandi ? 1 : 2))
                .ThenBy(r => r.BaslangicZamani)
                .ToListAsync();

            return veri;
        }

        public async Task<IslemSonucu> OnaylaAsync(int randevuId, int? aktifVeterinerId, bool isAdmin)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null)
                return new IslemSonucu { Bulunamadi = true };

            if (!YetkiliMi(randevu, aktifVeterinerId, isAdmin))
                return new IslemSonucu { Yetkisiz = true };

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return new IslemSonucu
                {
                    Basarili = false,
                    Mesaj = "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir."
                };
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _context.SaveChangesAsync();

            return IslemSonucu.BasariliSonuc("Randevu onaylandı ve hasta takviminize eklendi.");
        }

        public async Task<IslemSonucu> ReddetAsync(int randevuId, int? aktifVeterinerId, bool isAdmin)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null)
                return new IslemSonucu { Bulunamadi = true };

            if (!YetkiliMi(randevu, aktifVeterinerId, isAdmin))
                return new IslemSonucu { Yetkisiz = true };

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            {
                return new IslemSonucu
                {
                    Basarili = false,
                    Mesaj = "Tamamlanmış veya iptal edilmiş randevular reddedilemez."
                };
            }

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _context.SaveChangesAsync();

            return IslemSonucu.BasariliSonuc("Randevu reddedildi ve ilgili saat dilimi yeniden boşa çıkarıldı.");
        }

        public async Task<MuayeneFormSonucu> MuayeneFormuGetirAsync(int randevuId, int? aktifVeterinerId, bool isAdmin)
        {
            var randevu = await RandevuDetayGetirAsync(randevuId);
            if (randevu == null)
                return new MuayeneFormSonucu { Bulunamadi = true };

            if (!YetkiliMi(randevu, aktifVeterinerId, isAdmin))
                return new MuayeneFormSonucu { Yetkisiz = true };

            if (randevu.Durum == RandevuDurumu.Reddedildi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                return new MuayeneFormSonucu
                {
                    Basarili = false,
                    HataMesaji = "Reddedilmiş veya iptal edilmiş randevular için muayene kaydı girilemez."
                };
            }

            return new MuayeneFormSonucu { Basarili = true, Randevu = randevu };
        }

        public async Task<MuayeneTamamlaSonucu> MuayeneTamamlaAsync(int randevuId, MuayeneTamamlaViewModel model, int? aktifVeterinerId, bool isAdmin, bool modelStateGecerli)
        {
            var randevu = await RandevuDetayGetirAsync(randevuId);
            if (randevu == null)
                return new MuayeneTamamlaSonucu { Bulunamadi = true };

            if (!YetkiliMi(randevu, aktifVeterinerId, isAdmin))
                return new MuayeneTamamlaSonucu { Yetkisiz = true };

            if (randevu.Durum == RandevuDurumu.Reddedildi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                return new MuayeneTamamlaSonucu
                {
                    Basarili = false,
                    HataMesaji = "Bu randevunun durumu muayene kaydı girmeye uygun değil."
                };
            }

            var hatalar = new List<AlanHatasi>();
            if (model.AsiEklendiMi && string.IsNullOrWhiteSpace(model.YeniAsiAdi))
            {
                hatalar.Add(new AlanHatasi
                {
                    Alan = "YeniAsiAdi",
                    Mesaj = "Aşı seçeneği işaretlendiğinde aşı adı girilmelidir."
                });
            }

            if (hatalar.Any() || !modelStateGecerli)
            {
                return new MuayeneTamamlaSonucu
                {
                    Basarili = false,
                    FormuYenidenGoster = true,
                    AlanHatalari = hatalar,
                    Randevu = randevu
                };
            }

            randevu.MuayeneNotu = model.MuayeneNotu.Trim();
            randevu.Durum = RandevuDurumu.Tamamlandi;

            if (model.AsiEklendiMi && !string.IsNullOrWhiteSpace(model.YeniAsiAdi))
            {
                _context.AsiKayitlari.Add(new AsiKaydi
                {
                    EvcilHayvanId = randevu.EvcilHayvanId,
                    AsiAdi = model.YeniAsiAdi.Trim(),
                    YapildigiTarih = DateTime.Today,
                    SonrakiDozTarihi = model.SonrakiDozTarihi?.Date
                });
            }

            await _context.SaveChangesAsync();

            return new MuayeneTamamlaSonucu
            {
                Basarili = true,
                Randevu = randevu,
                Mesaj = $"{randevu.EvcilHayvan?.Ad} için muayene notu kaydedildi ve randevu tamamlandı."
            };
        }

        private async Task<IslemSonucu> AdminYeniHastaRandevuOlusturAsync(RandevuOlusturViewModel model, string currentUserId)
        {
            var hatalar = new List<AlanHatasi>();

            if (string.IsNullOrWhiteSpace(model.YeniHayvanAd))
                hatalar.Add(new AlanHatasi { Alan = string.Empty, Mesaj = "Yeni hasta adı zorunludur." });

            if (string.IsNullOrWhiteSpace(model.YeniHayvanTur))
                hatalar.Add(new AlanHatasi { Alan = string.Empty, Mesaj = "Yeni hasta türü zorunludur." });

            if (model.YeniSahipOlustur &&
                (string.IsNullOrWhiteSpace(model.YeniSahipAdSoyad) || string.IsNullOrWhiteSpace(model.YeniSahipEmail)))
            {
                hatalar.Add(new AlanHatasi
                {
                    Alan = string.Empty,
                    Mesaj = "Yeni sahip için Ad Soyad ve E-posta alanları zorunludur."
                });
            }

            if (!TimeSpan.TryParse(model.SecilenSaat, out var saat))
            {
                hatalar.Add(new AlanHatasi { Alan = "SecilenSaat", Mesaj = "Lütfen müsait bir saat dilimi seçiniz." });
            }

            if (hatalar.Any())
                return new IslemSonucu { Basarili = false, AlanHatalari = hatalar };

            IDbContextTransaction? transaction = null;
            if (_context.Database.CurrentTransaction == null)
                transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                string? secilenSahipId = model.SahipId;
                string? yeniSifre = null;

                if (model.YeniSahipOlustur)
                {
                    string eposta = model.YeniSahipEmail!.Trim();
                    var mevcutKullanici = await _userManager.FindByEmailAsync(eposta);
                    if (mevcutKullanici != null)
                    {
                        secilenSahipId = mevcutKullanici.Id;
                    }
                    else
                    {
                        yeniSifre = RastgeleSifreUret();
                        var yeniUser = new ApplicationUser
                        {
                            UserName = eposta,
                            Email = eposta,
                            AdSoyad = model.YeniSahipAdSoyad!.Trim(),
                            EmailConfirmed = true
                        };
                        var createRes = await _userManager.CreateAsync(yeniUser, yeniSifre);
                        if (createRes.Succeeded)
                        {
                            var rolRes = await _userManager.AddToRoleAsync(yeniUser, KlinikSabitleri.RolUye);
                            if (rolRes.Succeeded)
                                secilenSahipId = yeniUser.Id;
                            else
                                hatalar.AddRange(rolRes.Errors.Select(e => new AlanHatasi { Alan = string.Empty, Mesaj = e.Description }));
                        }
                        else
                        {
                            hatalar.AddRange(createRes.Errors.Select(e => new AlanHatasi { Alan = string.Empty, Mesaj = e.Description }));
                        }
                    }
                }
                else if (string.IsNullOrWhiteSpace(secilenSahipId))
                {
                    secilenSahipId = currentUserId;
                }

                if (hatalar.Any() || string.IsNullOrWhiteSpace(secilenSahipId))
                {
                    return new IslemSonucu { Basarili = false, AlanHatalari = hatalar };
                }

                var yeniHayvan = new EvcilHayvan
                {
                    Ad = model.YeniHayvanAd!.Trim(),
                    Tur = model.YeniHayvanTur!.Trim(),
                    Irk = string.IsNullOrWhiteSpace(model.YeniHayvanIrk) ? "Belirtilmedi" : model.YeniHayvanIrk.Trim(),
                    SahipId = secilenSahipId
                };

                _context.EvcilHayvanlar.Add(yeniHayvan);
                await _context.SaveChangesAsync();

                var baslangicZamani = model.Tarih.Date.Add(saat);
                var sonuc = await _klinikServisi.RandevuOlusturAsync(
                    secilenSahipId,
                    yeniHayvan.Id,
                    model.VeterinerId,
                    model.HizmetId,
                    baslangicZamani);

                if (!sonuc.Basarili)
                {
                    return new IslemSonucu
                    {
                        Basarili = false,
                        Mesaj = sonuc.Mesaj,
                        AlanHatalari = new List<AlanHatasi> { new() { Alan = string.Empty, Mesaj = sonuc.Mesaj } }
                    };
                }

                if (transaction != null)
                    await transaction.CommitAsync();

                string mesaj = $"Yeni hasta ({yeniHayvan.Ad}) ve randevu başarıyla oluşturuldu.";
                if (!string.IsNullOrEmpty(yeniSifre))
                {
                    mesaj += $" Yeni sahip hesabı oluşturuldu. Geçici şifre: {yeniSifre}";
                }

                return IslemSonucu.BasariliSonuc(mesaj);
            }
            finally
            {
                if (transaction != null)
                    await transaction.DisposeAsync();
            }
        }

        private static bool YetkiliMi(Randevu randevu, int? aktifVeterinerId, bool isAdmin)
        {
            if (isAdmin) return true;
            return aktifVeterinerId.HasValue && randevu.VeterinerId == aktifVeterinerId.Value;
        }

        private async Task<Randevu?> RandevuDetayGetirAsync(int id)
        {
            return await _context.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        private static string RastgeleSifreUret()
        {
            const string buyukHarfler = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string kucukHarfler = "abcdefghijkmnopqrstuvwxyz";
            const string rakamlar = "23456789";
            const string ozelKarakterler = "!@#$%*?";
            const string tumKarakterler = buyukHarfler + kucukHarfler + rakamlar + ozelKarakterler;
            const int uzunluk = 12;

            var karakterler = new List<char>
            {
                buyukHarfler[RandomNumberGenerator.GetInt32(buyukHarfler.Length)],
                kucukHarfler[RandomNumberGenerator.GetInt32(kucukHarfler.Length)],
                rakamlar[RandomNumberGenerator.GetInt32(rakamlar.Length)],
                ozelKarakterler[RandomNumberGenerator.GetInt32(ozelKarakterler.Length)]
            };

            while (karakterler.Count < uzunluk)
            {
                karakterler.Add(tumKarakterler[RandomNumberGenerator.GetInt32(tumKarakterler.Length)]);
            }

            for (int i = karakterler.Count - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (karakterler[i], karakterler[j]) = (karakterler[j], karakterler[i]);
            }

            return new string(karakterler.ToArray());
        }
    }
}
