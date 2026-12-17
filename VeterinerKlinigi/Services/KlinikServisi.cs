using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class KlinikServisi : IKlinikServisi
    {
        private readonly AppDbContext _context;
        private readonly ITriyajServisi _triyajServisi;

        public KlinikServisi(AppDbContext context, ITriyajServisi triyajServisi)
        {
            _context = context;
            _triyajServisi = triyajServisi;
        }

        public async Task<Klinik> GetKlinikAsync()
        {
            var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
            return klinik ?? new Klinik
            {
                Ad = KlinikSabitleri.VarsayilanKlinikAd,
                Adres = KlinikSabitleri.VarsayilanKlinikAdres,
                Telefon = KlinikSabitleri.VarsayilanKlinikTelefon,
                AcilisSaati = KlinikSabitleri.VarsayilanAcilisSaati,
                KapanisSaati = KlinikSabitleri.VarsayilanKapanisSaati
            };
        }

        public async Task<List<HizmetDto>> GetHizmetlerAsync()
        {
            return await _context.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToListAsync();
        }

        public async Task<List<HekimDto>> GetHekimlerAsync()
        {
            return await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .OrderBy(v => v.Id)
                .Select(v => new HekimDto
                {
                    Id = v.Id,
                    AdSoyad = v.User != null ? v.User.AdSoyad : "Veteriner Hekim",
                    UzmanlikAlani = v.UzmanlikAlani,
                    MusaitlikBaslangic = v.MusaitlikBaslangic,
                    MusaitlikBitis = v.MusaitlikBitis,
                    Hizmetler = v.VeterinerHizmetler
                        .Where(vh => vh.Hizmet != null)
                        .Select(vh => new HizmetDto
                        {
                            Id = vh.Hizmet!.Id,
                            Ad = vh.Hizmet.Ad,
                            SureDakika = vh.Hizmet.SureDakika,
                            Ucret = vh.Hizmet.Ucret
                        })
                        .ToList()
                })
                .ToListAsync();
        }

        public async Task<List<EvcilHayvanDto>> GetKullanicininHayvanlariAsync(string userId)
        {
            return await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Ad)
                .Select(h => new EvcilHayvanDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Tur = h.Tur,
                    Irk = h.Irk,
                    Kilo = h.Kilo
                })
                .ToListAsync();
        }

        public async Task<List<RandevuDto>> GetKullanicininRandevulariAsync(string userId)
        {
            return await _context.Randevular
                .AsNoTracking()
                .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId)
                .OrderByDescending(r => r.BaslangicZamani)
                .Select(r => new RandevuDto
                {
                    Id = r.Id,
                    EvcilHayvanAdi = r.EvcilHayvan != null ? r.EvcilHayvan.Ad : "-",
                    HizmetAdi = r.Hizmet != null ? r.Hizmet.Ad : "-",
                    VeterinerAdi = r.Veteriner != null && r.Veteriner.User != null ? "Dr. " + r.Veteriner.User.AdSoyad : "-",
                    BaslangicZamani = r.BaslangicZamani,
                    BitisZamani = r.BitisZamani,
                    Ucret = r.Ucret,
                    Durum = r.Durum.ToString()
                })
                .ToListAsync();
        }

        public async Task<List<HizmetCiroRaporuDto>> GetHizmetCiroRaporuAsync()
        {
            var gruplar = await _context.Randevular
                .AsNoTracking()
                .GroupBy(r => r.HizmetId)
                .Select(g => new
                {
                    HizmetId = g.Key,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(r => r.Ucret)
                })
                .ToListAsync();

            var hizmetAdlari = await _context.Hizmetler
                .AsNoTracking()
                .ToDictionaryAsync(h => h.Id, h => h.Ad);

            return gruplar
                .Select(g => new HizmetCiroRaporuDto
                {
                    HizmetId = g.HizmetId,
                    HizmetAdi = hizmetAdlari.TryGetValue(g.HizmetId, out var ad) ? ad : "-",
                    RandevuSayisi = g.RandevuSayisi,
                    ToplamCiro = g.ToplamCiro
                })
                .OrderByDescending(r => r.ToplamCiro)
                .ToList();
        }

        public async Task<UygunSaatSorguSonucu> GetUygunSaatlerAsync(int hizmetId, DateTime tarih)
        {
            var klinik = await GetKlinikAsync();
            string klinikSaatMetni = KlinikSaatMetni(klinik);

            if (hizmetId <= 0)
            {
                return new UygunSaatSorguSonucu
                {
                    Basarili = false,
                    HataTuru = SaatSorguHataTuru.GecersizHizmet,
                    Mesaj = "Lütfen önce bir hizmet seçiniz."
                };
            }

            var secilenGun = tarih.Date;
            if (secilenGun < DateTime.Today)
            {
                return new UygunSaatSorguSonucu
                {
                    Basarili = false,
                    HataTuru = SaatSorguHataTuru.GecmisTarih,
                    Mesaj = "Geçmiş bir tarih seçilemez."
                };
            }

            if (secilenGun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                return new UygunSaatSorguSonucu
                {
                    Basarili = false,
                    HataTuru = SaatSorguHataTuru.HaftaSonu,
                    Mesaj = $"Kliniğimiz yalnızca hafta içi ({klinikSaatMetni}) hizmet vermektedir."
                };
            }

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return new UygunSaatSorguSonucu
                {
                    Basarili = true,
                    HizmetBulunamadi = true,
                    Tarih = secilenGun,
                    Hekimler = new List<UygunSaatSonucu>()
                };
            }

            var ertesiGun = secilenGun.AddDays(1);

            var veterinerler = await _context.Veterinerler
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.Randevular.Where(r =>
                    r.BaslangicZamani >= secilenGun &&
                    r.BaslangicZamani < ertesiGun &&
                    r.Durum != RandevuDurumu.Reddedildi &&
                    r.Durum != RandevuDurumu.IptalEdildi))
                .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                .ToListAsync();

            var sonuclar = new List<UygunSaatSonucu>();
            TimeSpan adim = TimeSpan.FromMinutes(KlinikSabitleri.VarsayilanSlotAdimiDakika);

            foreach (var vet in veterinerler)
            {
                var uygunSlotlar = new List<string>();
                var musaitBaslangic = vet.MusaitlikBaslangic > klinik.AcilisSaati
                    ? vet.MusaitlikBaslangic
                    : klinik.AcilisSaati;
                var musaitBitis = vet.MusaitlikBitis < klinik.KapanisSaati
                    ? vet.MusaitlikBitis
                    : klinik.KapanisSaati;

                TimeSpan suAnkiSaat = musaitBaslangic;

                while (suAnkiSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika)) <= musaitBitis)
                {
                    DateTime adayBaslangic = secilenGun.Add(suAnkiSaat);
                    DateTime adayBitis = adayBaslangic.AddMinutes(hizmet.SureDakika);

                    if (adayBaslangic > DateTime.Now)
                    {
                        bool cakisiyor = vet.Randevular.Any(r =>
                            adayBaslangic < r.BitisZamani && adayBitis > r.BaslangicZamani);

                        if (!cakisiyor)
                        {
                            uygunSlotlar.Add(suAnkiSaat.ToString(@"hh\:mm"));
                        }
                    }

                    suAnkiSaat = suAnkiSaat.Add(adim);
                }

                sonuclar.Add(new UygunSaatSonucu
                {
                    VeterinerId = vet.Id,
                    VeterinerAdSoyad = vet.User?.AdSoyad ?? "Veteriner Hekim",
                    UzmanlikAlani = vet.UzmanlikAlani,
                    MusaitSaatler = uygunSlotlar
                });
            }

            return new UygunSaatSorguSonucu
            {
                Basarili = true,
                Tarih = secilenGun,
                Hekimler = sonuclar
            };
        }

        public async Task<List<AsiTakvimSonucu>> GetAsiTakvimiAsync(string userId, string? hayvanAdi = null, bool tumKayitlar = false)
        {
            var sorgu = _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .AsQueryable();

            if (!tumKayitlar)
            {
                sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId);
            }

            if (!string.IsNullOrWhiteSpace(hayvanAdi))
            {
                string aranan = TurkceMetinYardimcisi.Kucult(hayvanAdi.Trim());
                sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.Ad.ToLower().Contains(aranan));
            }

            var kayitlar = await sorgu
                .OrderByDescending(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
                .ToListAsync();

            var bugun = DateTime.Today;

            return kayitlar.Select(a => new AsiTakvimSonucu
            {
                EvcilHayvanAdi = a.EvcilHayvan?.Ad ?? "-",
                TurIrk = a.EvcilHayvan != null ? $"{a.EvcilHayvan.Tur} / {a.EvcilHayvan.Irk}" : "-",
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Durum = AsiKurallari.DurumEtiketi(a.SonrakiDozTarihi, bugun)
            }).ToList();
        }

        public async Task<RandevuIslemSonucu> RandevuOlusturAsync(string userId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangicZamani)
        {
            if (baslangicZamani <= DateTime.Now)
            {
                return new RandevuIslemSonucu
                {
                    Basarili = false,
                    Mesaj = "Geçmiş bir tarih veya saate randevu oluşturulamaz."
                };
            }

            var klinik = await GetKlinikAsync();

            IDbContextTransaction? transaction = null;
            if (_context.Database.CurrentTransaction == null)
            {
                transaction = await _context.Database.BeginTransactionAsync();
            }

            try
            {
                var hayvan = await _context.EvcilHayvanlar
                    .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == userId);
                if (hayvan == null)
                {
                    return new RandevuIslemSonucu
                    {
                        Basarili = false,
                        Mesaj = "Seçilen evcil hayvan bulunamadı veya bu işlem için yetkiniz yok."
                    };
                }

                var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
                if (hizmet == null)
                {
                    return new RandevuIslemSonucu
                    {
                        Basarili = false,
                        Mesaj = "Seçilen hizmet bulunamadı."
                    };
                }

                var veteriner = await _context.Veterinerler
                    .Include(v => v.User)
                    .Include(v => v.VeterinerHizmetler)
                    .FirstOrDefaultAsync(v => v.Id == veterinerId);

                if (veteriner == null)
                {
                    return new RandevuIslemSonucu
                    {
                        Basarili = false,
                        Mesaj = "Seçilen veteriner hekim bulunamadı."
                    };
                }

                if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                {
                    return new RandevuIslemSonucu
                    {
                        Basarili = false,
                        Mesaj = $"Dr. {veteriner.User?.AdSoyad} '{hizmet.Ad}' hizmetini vermemektedir."
                    };
                }

                var musaitBaslangic = veteriner.MusaitlikBaslangic > klinik.AcilisSaati
                    ? veteriner.MusaitlikBaslangic
                    : klinik.AcilisSaati;
                var musaitBitis = veteriner.MusaitlikBitis < klinik.KapanisSaati
                    ? veteriner.MusaitlikBitis
                    : klinik.KapanisSaati;

                DateTime bitisZamani = baslangicZamani.AddMinutes(hizmet.SureDakika);

                if (baslangicZamani.Date != bitisZamani.Date ||
                    baslangicZamani.TimeOfDay < musaitBaslangic ||
                    bitisZamani.TimeOfDay > musaitBitis)
                {
                    return new RandevuIslemSonucu
                    {
                        Basarili = false,
                        Mesaj = $"Seçilen saat ({baslangicZamani:HH:mm} - {bitisZamani:HH:mm}), hekimin çalışma saatleri ({musaitBaslangic:hh\\:mm} - {musaitBitis:hh\\:mm}) dışındadır."
                    };
                }

                var cakisanRandevu = await _context.Randevular
                    .FirstOrDefaultAsync(r =>
                        r.VeterinerId == veterinerId &&
                        r.Durum != RandevuDurumu.Reddedildi &&
                        r.Durum != RandevuDurumu.IptalEdildi &&
                        baslangicZamani < r.BitisZamani &&
                        bitisZamani > r.BaslangicZamani);

                if (cakisanRandevu != null)
                {
                    return new RandevuIslemSonucu
                    {
                        Basarili = false,
                        Mesaj = $"Çakışma tespit edildi: Hekimin {cakisanRandevu.BaslangicZamani:HH:mm} - {cakisanRandevu.BitisZamani:HH:mm} saatleri arasında başka bir randevusu bulunmaktadır."
                    };
                }

                var yeniRandevu = new Randevu
                {
                    EvcilHayvanId = evcilHayvanId,
                    VeterinerId = veterinerId,
                    HizmetId = hizmetId,
                    BaslangicZamani = baslangicZamani,
                    BitisZamani = bitisZamani,
                    Ucret = hizmet.Ucret,
                    Durum = RandevuDurumu.Bekliyor
                };

                _context.Randevular.Add(yeniRandevu);
                await _context.SaveChangesAsync();

                if (transaction != null)
                    await transaction.CommitAsync();

                return new RandevuIslemSonucu
                {
                    Basarili = true,
                    Mesaj = "Randevunuz 'Bekliyor' durumunda başarıyla oluşturuldu.",
                    Randevu = yeniRandevu
                };
            }
            finally
            {
                if (transaction != null)
                    await transaction.DisposeAsync();
            }
        }

        public async Task<UzmanOneriSonucu> UzmanOnerAsync(string belirtiler, DateTime tarih)
        {
            if (string.IsNullOrWhiteSpace(belirtiler))
            {
                return new UzmanOneriSonucu
                {
                    Basarili = false,
                    Mesaj = "Lütfen değerlendirilecek belirtileri giriniz."
                };
            }

            if (tarih.Date < DateTime.Today)
            {
                return new UzmanOneriSonucu
                {
                    Basarili = false,
                    Mesaj = "Geçmiş bir tarih için saat önerisi yapılamaz."
                };
            }

            var klinik = await GetKlinikAsync();
            if (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                return new UzmanOneriSonucu
                {
                    Basarili = false,
                    Mesaj = $"Kliniğimiz yalnızca hafta içi ({KlinikSaatMetni(klinik)}) hizmet vermektedir. Lütfen hafta içi bir tarih seçiniz."
                };
            }

            // 1. Deterministik Triyaj Kuralları (Belirti -> Uzmanlık ve Ön Tanı Kategorisi)
            var triyaj = _triyajServisi.Degerlendir(belirtiler);
            string secilenKategori = triyaj.Kategori;
            string hedefUzmanlik = triyaj.UzmanlikAnahtari;

            // 2. Veritabanındaki Gerçek Hekim ve Hizmetlerle Eşleştir
            var veterinerler = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .ToListAsync();

            var hizmetler = await _context.Hizmetler.AsNoTracking().ToListAsync();
            if (!veterinerler.Any() || !hizmetler.Any())
            {
                return new UzmanOneriSonucu
                {
                    Basarili = false,
                    Mesaj = "Klinikte tanımlı veteriner hekim veya hizmet kaydı bulunamadı."
                };
            }

            // İlgili uzmanlık alanına sahip hekimleri ara; yoksa genel/dahiliye hekimine yönlendir
            var eslesenHekimler = veterinerler
                .Where(v => TurkceMetinYardimcisi.Kucult(v.UzmanlikAlani).Contains(hedefUzmanlik))
                .ToList();

            bool tamUzmanBulundu = eslesenHekimler.Any();
            if (!tamUzmanBulundu)
            {
                eslesenHekimler = veterinerler
                    .Where(v => TurkceMetinYardimcisi.Kucult(v.UzmanlikAlani).Contains("iç") || TurkceMetinYardimcisi.Kucult(v.UzmanlikAlani).Contains("genel"))
                    .ToList();

                if (!eslesenHekimler.Any())
                    eslesenHekimler = veterinerler;
            }

            var hedefVetIds = eslesenHekimler.Select(v => v.Id).ToHashSet();

            // Seçilen hekimlerin verebildiği en uygun hizmeti (tercihen muayene/ilgili hizmet) seç
            var adayHizmetler = eslesenHekimler
                .SelectMany(v => v.VeterinerHizmetler)
                .Where(vh => vh.Hizmet != null)
                .Select(vh => vh.Hizmet!)
                .DistinctBy(h => h.Id)
                .ToList();

            var secilenHizmet = adayHizmetler.FirstOrDefault(h => TurkceMetinYardimcisi.Kucult(h.Ad).Contains(hedefUzmanlik))
                ?? adayHizmetler.FirstOrDefault(h => TurkceMetinYardimcisi.Kucult(h.Ad).Contains("muayene"))
                ?? adayHizmetler.FirstOrDefault()
                ?? hizmetler.First();

            var saatSonucu = await GetUygunSaatlerAsync(secilenHizmet.Id, tarih.Date);
            var tumSlotlar = saatSonucu.Hekimler;
            var filtrelenmisSlotlar = tumSlotlar
                .Where(s => hedefVetIds.Contains(s.VeterinerId))
                .ToList();

            if (!filtrelenmisSlotlar.Any())
                filtrelenmisSlotlar = tumSlotlar;

            string onerilenUzmanlikEtiketi = filtrelenmisSlotlar.FirstOrDefault()?.UzmanlikAlani
                ?? eslesenHekimler.First().UzmanlikAlani;

            string aciklamaMesaji = tamUzmanBulundu
                ? $"Girilen belirtiler '{secilenKategori}' kapsamında değerlendirilerek {onerilenUzmanlikEtiketi} uzmanına yönlendirildi."
                : $"Girilen belirtiler '{secilenKategori}' kapsamında değerlendirildi; ön muayene için {onerilenUzmanlikEtiketi} birimi önerildi.";

            return new UzmanOneriSonucu
            {
                Basarili = true,
                Mesaj = aciklamaMesaji,
                OnTaniKategorisi = secilenKategori,
                OnerilenUzmanlik = onerilenUzmanlikEtiketi,
                OnerilenHizmetId = secilenHizmet.Id,
                OnerilenHizmetAdi = secilenHizmet.Ad,
                SureDakika = secilenHizmet.SureDakika,
                Ucret = secilenHizmet.Ucret,
                Tarih = tarih.Date,
                UygunHekimler = filtrelenmisSlotlar
            };
        }

        private static string KlinikSaatMetni(Klinik klinik)
        {
            return $"{klinik.AcilisSaati:hh\\:mm} – {klinik.KapanisSaati:hh\\:mm}";
        }
    }
}
