using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IFotografServisi _fotografServisi;

        public EvcilHayvanController(AppDbContext context, IFotografServisi fotografServisi)
        {
            _context = context;
            _fotografServisi = fotografServisi;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsStaff() => User.IsInRole(KlinikSabitleri.RolAdmin) || User.IsInRole(KlinikSabitleri.RolVeteriner);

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
        [Authorize(Roles = KlinikSabitleri.RollerUyeAdmin)]
        public IActionResult Create()
        {
            return View(new EvcilHayvanFormViewModel());
        }

        // POST: /EvcilHayvan/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = KlinikSabitleri.RollerUyeAdmin)]
        public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
        {
            var fotografHatasi = await _fotografServisi.DogrulaAsync(model.FotografDosyasi);
            if (fotografHatasi != null)
                ModelState.AddModelError("FotografDosyasi", fotografHatasi);

            if (!ModelState.IsValid)
                return View(model);

            string? kaydedilenYol = null;
            if (model.FotografDosyasi != null && model.FotografDosyasi.Length > 0)
            {
                kaydedilenYol = await _fotografServisi.KaydetAsync(model.FotografDosyasi);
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
        [Authorize(Roles = KlinikSabitleri.RollerUyeAdmin)]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            if (!User.IsInRole(KlinikSabitleri.RolAdmin) && hayvan.SahipId != userId)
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
        [Authorize(Roles = KlinikSabitleri.RollerUyeAdmin)]
        public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            if (!User.IsInRole(KlinikSabitleri.RolAdmin) && hayvan.SahipId != userId)
                return Forbid();

            var fotografHatasi = await _fotografServisi.DogrulaAsync(model.FotografDosyasi);
            if (fotografHatasi != null)
                ModelState.AddModelError("FotografDosyasi", fotografHatasi);

            if (!ModelState.IsValid)
            {
                model.MevcutFotografYolu = hayvan.FotografYolu;
                return View(model);
            }

            if (model.FotografDosyasi != null && model.FotografDosyasi.Length > 0)
            {
                var eskiYol = hayvan.FotografYolu;
                hayvan.FotografYolu = await _fotografServisi.KaydetAsync(model.FotografDosyasi);
                _fotografServisi.Sil(eskiYol);
            }
            else if (model.FotografiKaldir && !string.IsNullOrEmpty(hayvan.FotografYolu))
            {
                _fotografServisi.Sil(hayvan.FotografYolu);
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
        [Authorize(Roles = KlinikSabitleri.RollerUyeAdmin)]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Randevular)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            if (!User.IsInRole(KlinikSabitleri.RolAdmin) && hayvan.SahipId != userId)
                return Forbid();

            if (hayvan.Randevular.Any())
            {
                TempData["Hata"] = "Randevu geçmişi bulunan evcil hayvan kaydı silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var eskiYol = hayvan.FotografYolu;
            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();

            _fotografServisi.Sil(eskiYol);
            TempData["Basari"] = "Evcil hayvan kaydı ve ilişkili verileri silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
