using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class KlinikServisi : IKlinikServisi
    {
        private readonly AppDbContext _context;

        public KlinikServisi(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<UygunSaatSonucu>> GetUygunSaatlerAsync(int hizmetId, DateTime tarih)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return new List<UygunSaatSonucu>();

            var secilenGun = tarih.Date;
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
            TimeSpan adim = TimeSpan.FromMinutes(30);

            foreach (var vet in veterinerler)
            {
                var uygunSlotlar = new List<string>();
                TimeSpan suAnkiSaat = vet.MusaitlikBaslangic;

                while (suAnkiSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika)) <= vet.MusaitlikBitis)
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

            return sonuclar;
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
                string aranan = TurkceKucult(hayvanAdi.Trim());
                sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.Ad.ToLower().Contains(aranan));
            }

            var kayitlar = await sorgu
                .OrderByDescending(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
                .ToListAsync();

            var bugun = DateTime.Today;

            return kayitlar.Select(a =>
            {
                string durum = "Tamamlandı";
                if (a.SonrakiDozTarihi.HasValue)
                {
                    if (a.SonrakiDozTarihi.Value.Date < bugun)
                        durum = "Gecikmiş Doz";
                    else if (a.SonrakiDozTarihi.Value.Date <= bugun.AddDays(30))
                        durum = "Yaklaşıyor";
                    else
                        durum = "Planlandı";
                }

                return new AsiTakvimSonucu
                {
                    EvcilHayvanAdi = a.EvcilHayvan?.Ad ?? "-",
                    TurIrk = a.EvcilHayvan != null ? $"{a.EvcilHayvan.Tur} / {a.EvcilHayvan.Irk}" : "-",
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    Durum = durum
                };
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

            DateTime bitisZamani = baslangicZamani.AddMinutes(hizmet.SureDakika);

            if (baslangicZamani.Date != bitisZamani.Date ||
                baslangicZamani.TimeOfDay < veteriner.MusaitlikBaslangic ||
                bitisZamani.TimeOfDay > veteriner.MusaitlikBitis)
            {
                return new RandevuIslemSonucu
                {
                    Basarili = false,
                    Mesaj = $"Seçilen saat ({baslangicZamani:HH:mm} - {bitisZamani:HH:mm}), hekimin çalışma saatleri ({veteriner.MusaitlikBaslangic:hh\\:mm} - {veteriner.MusaitlikBitis:hh\\:mm}) dışındadır."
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

            return new RandevuIslemSonucu
            {
                Basarili = true,
                Mesaj = "Randevunuz 'Bekliyor' durumunda başarıyla oluşturuldu.",
                Randevu = yeniRandevu
            };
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

            if (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                return new UzmanOneriSonucu
                {
                    Basarili = false,
                    Mesaj = "Kliniğimiz yalnızca hafta içi (09:00 – 18:00) hizmet vermektedir. Lütfen hafta içi bir tarih seçiniz."
                };
            }

            string metin = TurkceKucult(belirtiler);

            // 1. Deterministik Triyaj Kurallari (Belirti -> Uzmanlik ve On Tani Kategorisi)
            var kurallar = new List<(string Kategori, string UzmanlikAnahtar, string[] BelirtiAnahtarlari)>
            {
                ("Dermatolojik ve Kulak Bulguları", "dermatoloji", new[] { "kaşıntı", "tüy", "kızarıklık", "deri", "egzama", "mantar", "kulak", "pire", "kene", "kepek", "yara", "kabuk" }),
                ("Ortopedi, Travma ve Cerrahi Bulgular", "cerrahi", new[] { "topallama", "aksama", "kırık", "çarpma", "düşme", "kanama", "şişlik", "ameliyat", "kısırlaştırma", "travma", "incinme", "yutma" }),
                ("Ağız ve Diş Sağlığı Bulguları", "diş", new[] { "diş", "ağız kokusu", "diş eti", "salya", "çiğneme", "tartar" }),
                ("Göz Hastalıkları Bulguları", "göz", new[] { "göz", "çapak", "sulanma", "görme" }),
                ("Koruyucu Hekimlik ve Aşı Takibi", "aşı", new[] { "aşı", "parazit", "rutin", "kontrol", "check-up" }),
                ("Sindirim, Solunum ve İç Hastalıkları Bulguları", "iç hastalıkları", new[] { "kusma", "ishal", "iştahsızlık", "ateş", "halsizlik", "öksürük", "hapşırık", "nefes", "idrar", "kabızlık", "titreme", "mide", "karın" })
            };

            string secilenKategori = "Genel Klinik Değerlendirme";
            string hedefUzmanlik = "iç hastalıkları";

            foreach (var kural in kurallar)
            {
                if (kural.BelirtiAnahtarlari.Any(anahtar => metin.Contains(anahtar)))
                {
                    secilenKategori = kural.Kategori;
                    hedefUzmanlik = kural.UzmanlikAnahtar;
                    break;
                }
            }

            // 2. Veritabanindaki Gercek Hekim ve Hizmetlerle Eslestir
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

            // Ilgili uzmanlik alanina sahip hekimleri ara; yoksa genel/dahiliye hekimine yonlendir
            var eslesenHekimler = veterinerler
                .Where(v => TurkceKucult(v.UzmanlikAlani).Contains(hedefUzmanlik))
                .ToList();

            bool tamUzmanBulundu = eslesenHekimler.Any();
            if (!tamUzmanBulundu)
            {
                eslesenHekimler = veterinerler
                    .Where(v => TurkceKucult(v.UzmanlikAlani).Contains("iç") || TurkceKucult(v.UzmanlikAlani).Contains("genel"))
                    .ToList();

                if (!eslesenHekimler.Any())
                    eslesenHekimler = veterinerler;
            }

            var hedefVetIds = eslesenHekimler.Select(v => v.Id).ToHashSet();

            // Secilen hekimlerin verebildigi en uygun hizmeti (tercihen muayene/ilgili hizmet) sec
            var adayHizmetler = eslesenHekimler
                .SelectMany(v => v.VeterinerHizmetler)
                .Where(vh => vh.Hizmet != null)
                .Select(vh => vh.Hizmet!)
                .DistinctBy(h => h.Id)
                .ToList();

            var secilenHizmet = adayHizmetler.FirstOrDefault(h => TurkceKucult(h.Ad).Contains(hedefUzmanlik))
                ?? adayHizmetler.FirstOrDefault(h => TurkceKucult(h.Ad).Contains("muayene"))
                ?? adayHizmetler.FirstOrDefault()
                ?? hizmetler.First();

            var tumSlotlar = await GetUygunSaatlerAsync(secilenHizmet.Id, tarih.Date);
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

        private static string TurkceKucult(string metin)
        {
            return metin
                .Replace("İ", "i")
                .Replace("I", "ı")
                .Replace("Ş", "ş")
                .Replace("Ğ", "ğ")
                .Replace("Ü", "ü")
                .Replace("Ö", "ö")
                .Replace("Ç", "ç")
                .ToLowerInvariant();
        }
    }
}