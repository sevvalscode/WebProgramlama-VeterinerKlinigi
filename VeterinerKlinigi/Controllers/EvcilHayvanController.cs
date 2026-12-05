using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaksimumDosyaBoyutu = 5 * 1024 * 1024; // 5 MB

        public EvcilHayvanController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsStaff() => User.IsInRole("Admin") || User.IsInRole("Veteriner");

        // GET: /EvcilHayvan
        public async Task<IActionResult> Index(string? arama, string? tur)
        {
            var userId = GetCurrentUserId();
            var sorgu = _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                .AsQueryable();

            if (!IsStaff())
            {
                sorgu = sorgu.Where(h => h.SahipId == userId);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var k = arama.Trim();
                sorgu = sorgu.Where(h => h.Ad.Contains(k) || h.Irk.Contains(k) || (h.Sahip != null && h.Sahip.AdSoyad.Contains(k)));
            }

            if (!string.IsNullOrWhiteSpace(tur))
            {
                sorgu = sorgu.Where(h => h.Tur == tur);
            }

            ViewBag.Arama = arama;
            ViewBag.SeciliTur = tur;

            var liste = await sorgu.OrderByDescending(h => h.Id).ToListAsync();
            return View(liste);
        }

        // GET: /EvcilHayvan/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .Include(h => h.Randevular.OrderByDescending(r => r.BaslangicZamani))
                    .ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Veteriner)
                        .ThenInclude(v => v!.User)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            if (!IsStaff() && hayvan.SahipId != userId)
                return Forbid();

            return View(hayvan);
        }

        // GET: /EvcilHayvan/Create
        [Authorize(Roles = "Uye,Admin")]
        public IActionResult Create()
        {
            return View(new EvcilHayvanFormViewModel());
        }

        // POST: /EvcilHayvan/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
        {
            DogumTarihiDogrula(model.DogumTarihi);
            await FotografDogrulaAsync(model.FotografDosyasi);

            if (!ModelState.IsValid)
                return View(model);

            string? kaydedilenYol = null;
            if (model.FotografDosyasi != null && model.FotografDosyasi.Length > 0)
            {
                kaydedilenYol = await FotografKaydetAsync(model.FotografDosyasi);
            }

            var hayvan = new EvcilHayvan
            {
                Ad = model.Ad.Trim(),
                Tur = model.Tur.Trim(),
                Irk = model.Irk.Trim(),
                DogumTarihi = model.DogumTarihi.Date,
                Kilo = model.Kilo,
                FotografYolu = kaydedilenYol,
                SahipId = GetCurrentUserId()
            };

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} sağlık sistemine başarıyla kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /EvcilHayvan/Edit/5
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            if (!User.IsInRole("Admin") && hayvan.SahipId != userId)
                return Forbid();

            var model = new EvcilHayvanFormViewModel
            {
                Id = hayvan.Id,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                MevcutFotografYolu = hayvan.FotografYolu
            };

            return View(model);
        }

        // POST: /EvcilHayvan/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            if (!User.IsInRole("Admin") && hayvan.SahipId != userId)
                return Forbid();

            DogumTarihiDogrula(model.DogumTarihi);
            await FotografDogrulaAsync(model.FotografDosyasi);

            if (!ModelState.IsValid)
            {
                model.MevcutFotografYolu = hayvan.FotografYolu;
                return View(model);
            }

            if (model.FotografDosyasi != null && model.FotografDosyasi.Length > 0)
            {
                var eskiYol = hayvan.FotografYolu;
                hayvan.FotografYolu = await FotografKaydetAsync(model.FotografDosyasi);
                EskiFotografiSil(eskiYol);
            }
            else if (model.FotografiKaldir && !string.IsNullOrEmpty(hayvan.FotografYolu))
            {
                EskiFotografiSil(hayvan.FotografYolu);
                hayvan.FotografYolu = null;
            }

            hayvan.Ad = model.Ad.Trim();
            hayvan.Tur = model.Tur.Trim();
            hayvan.Irk = model.Irk.Trim();
            hayvan.DogumTarihi = model.DogumTarihi.Date;
            hayvan.Kilo = model.Kilo;

            await _context.SaveChangesAsync();
            TempData["Basari"] = $"{hayvan.Ad} bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /EvcilHayvan/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Randevular)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            if (!User.IsInRole("Admin") && hayvan.SahipId != userId)
                return Forbid();

            if (hayvan.Randevular.Any())
            {
                TempData["Hata"] = "Randevu geçmişi bulunan evcil hayvan kaydı silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var eskiYol = hayvan.FotografYolu;
            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();

            EskiFotografiSil(eskiYol);
            TempData["Basari"] = "Evcil hayvan kaydı ve ilişkili verileri silindi.";
            return RedirectToAction(nameof(Index));
        }

        private void DogumTarihiDogrula(DateTime dogumTarihi)
        {
            if (dogumTarihi.Date > DateTime.Today)
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi bugünden ileri bir tarih olamaz.");
            else if (dogumTarihi.Date < DateTime.Today.AddYears(-40))
                ModelState.AddModelError("DogumTarihi", "Lütfen geçerli bir doğum tarihi giriniz.");
        }

        private async Task FotografDogrulaAsync(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0)
                return;

            if (dosya.Length > MaksimumDosyaBoyutu)
            {
                ModelState.AddModelError("FotografDosyasi", "Fotoğraf boyutu en fazla 5 MB olabilir.");
                return;
            }

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(uzanti) || !IzinliUzantilar.Contains(uzanti))
            {
                ModelState.AddModelError("FotografDosyasi", "Yalnızca JPG, PNG veya WEBP formatında görsel yükleyebilirsiniz.");
                return;
            }

            if (!await GecerliGorselImzasiMiAsync(dosya, uzanti))
            {
                ModelState.AddModelError("FotografDosyasi", "Dosya içeriği seçilen görsel formatıyla uyuşmuyor (geçersiz dosya imzası).");
            }
        }

        private static async Task<bool> GecerliGorselImzasiMiAsync(IFormFile dosya, string uzanti)
        {
            await using var stream = dosya.OpenReadStream();
            var header = new byte[12];
            var okunan = await stream.ReadAsync(header, 0, header.Length);
            if (okunan < 8) return false;

            return uzanti switch
            {
                ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                          && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
                ".webp" => okunan >= 12
                           && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                           && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
                _ => false
            };
        }

        private async Task<string> FotografKaydetAsync(IFormFile dosya)
        {
            var klasor = Path.Combine(_env.WebRootPath, "uploads", "pets");
            Directory.CreateDirectory(klasor);

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            var guvenliDosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
            var tamYol = Path.Combine(klasor, guvenliDosyaAdi);

            await using var stream = new FileStream(tamYol, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await dosya.CopyToAsync(stream);

            return $"/uploads/pets/{guvenliDosyaAdi}";
        }

        private void EskiFotografiSil(string? goreliYol)
        {
            if (string.IsNullOrWhiteSpace(goreliYol)) return;

            var uploadsKok = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "pets"));
            var dosyaAdi = Path.GetFileName(goreliYol);
            var hedefTamYol = Path.GetFullPath(Path.Combine(uploadsKok, dosyaAdi));

            // Path Traversal koruması: yalnızca uploads/pets altındaki dosyalar silinebilir
            if (hedefTamYol.StartsWith(uploadsKok + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && System.IO.File.Exists(hedefTamYol))
            {
                System.IO.File.Delete(hedefTamYol);
            }
        }
    }
}