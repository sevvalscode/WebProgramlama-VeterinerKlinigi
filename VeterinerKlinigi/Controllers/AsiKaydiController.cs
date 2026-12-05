using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class AsiKaydiController : Controller
    {
        private readonly AppDbContext _context;

        public AsiKaydiController(AppDbContext context)
        {
            _context = context;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsStaff() => User.IsInRole("Admin") || User.IsInRole("Veteriner");

        // GET: /AsiKaydi?evcilHayvanId=...&durum=...
        public async Task<IActionResult> Index(int? evcilHayvanId, string? durum)
        {
            var userId = GetCurrentUserId();
            var bugun = DateTime.Today;

            var sorgu = _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .AsQueryable();

            if (!IsStaff())
            {
                sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId);
            }

            if (evcilHayvanId.HasValue)
            {
                var hayvan = await _context.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == evcilHayvanId.Value);
                if (hayvan == null) return NotFound();
                if (!IsStaff() && hayvan.SahipId != userId) return Forbid();

                sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
                ViewBag.SeciliHayvanId = evcilHayvanId.Value;
                ViewBag.SeciliHayvanAd = hayvan.Ad;
            }

            sorgu = durum switch
            {
                "gecikmis" => sorgu.Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date < bugun),
                "yaklasan" => sorgu.Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun && a.SonrakiDozTarihi.Value.Date <= bugun.AddDays(30)),
                "planli" => sorgu.Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date > bugun.AddDays(30)),
                "tamamlandi" => sorgu.Where(a => !a.SonrakiDozTarihi.HasValue),
                _ => sorgu
            };

            ViewBag.SeciliDurum = durum;

            var liste = await sorgu
                .OrderByDescending(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
                .ToListAsync();

            return View(liste);
        }

        // GET: /AsiKaydi/Create?evcilHayvanId=...
        public async Task<IActionResult> Create(int? evcilHayvanId)
        {
            var userId = GetCurrentUserId();
            if (evcilHayvanId.HasValue)
            {
                var hayvan = await _context.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == evcilHayvanId.Value);
                if (hayvan == null) return NotFound();
                if (!IsStaff() && hayvan.SahipId != userId) return Forbid();
            }

            await HayvanListesiniYukleAsync(evcilHayvanId);
            var model = new AsiKaydiFormViewModel
            {
                YapildigiTarih = DateTime.Today,
                SonrakiDozTarihi = DateTime.Today.AddYears(1),
                EvcilHayvanId = evcilHayvanId ?? 0
            };
            return View(model);
        }

        // POST: /AsiKaydi/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AsiKaydiFormViewModel model)
        {
            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);

            if (hayvan == null)
            {
                ModelState.AddModelError("EvcilHayvanId", "Geçerli bir evcil hayvan seçiniz.");
            }
            else if (!IsStaff() && hayvan.SahipId != userId)
            {
                return Forbid();
            }

            TarihKurallariniDogrula(model);

            if (!ModelState.IsValid)
            {
                await HayvanListesiniYukleAsync(model.EvcilHayvanId);
                return View(model);
            }

            var kayit = new AsiKaydi
            {
                EvcilHayvanId = model.EvcilHayvanId,
                AsiAdi = model.AsiAdi.Trim(),
                YapildigiTarih = model.YapildigiTarih.Date,
                SonrakiDozTarihi = model.SonrakiDozTarihi?.Date
            };

            _context.AsiKayitlari.Add(kayit);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{kayit.AsiAdi} kaydı başarıyla eklendi.";
            return RedirectToAction(nameof(Index), new { evcilHayvanId = model.EvcilHayvanId });
        }

        // GET: /AsiKaydi/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetCurrentUserId();
            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit == null) return NotFound();

            if (!IsStaff() && kayit.EvcilHayvan?.SahipId != userId)
                return Forbid();

            await HayvanListesiniYukleAsync(kayit.EvcilHayvanId);
            var model = new AsiKaydiFormViewModel
            {
                Id = kayit.Id,
                EvcilHayvanId = kayit.EvcilHayvanId,
                AsiAdi = kayit.AsiAdi,
                YapildigiTarih = kayit.YapildigiTarih,
                SonrakiDozTarihi = kayit.SonrakiDozTarihi
            };
            return View(model);
        }

        // POST: /AsiKaydi/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AsiKaydiFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var userId = GetCurrentUserId();
            var mevcut = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (mevcut == null) return NotFound();

            // 1. Mevcut kaydın sahipliğini doğrula
            if (!IsStaff() && mevcut.EvcilHayvan?.SahipId != userId)
                return Forbid();

            // 2. Hedef hayvanın da kullanıcıya ait olduğunu doğrula (IDOR değiştirme engeli)
            var hedefHayvan = await _context.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
            if (hedefHayvan == null)
            {
                ModelState.AddModelError("EvcilHayvanId", "Geçerli bir evcil hayvan seçiniz.");
            }
            else if (!IsStaff() && hedefHayvan.SahipId != userId)
            {
                return Forbid();
            }

            TarihKurallariniDogrula(model);

            if (!ModelState.IsValid)
            {
                await HayvanListesiniYukleAsync(model.EvcilHayvanId);
                return View(model);
            }

            mevcut.AsiAdi = model.AsiAdi.Trim();
            mevcut.YapildigiTarih = model.YapildigiTarih.Date;
            mevcut.SonrakiDozTarihi = model.SonrakiDozTarihi?.Date;
            mevcut.EvcilHayvanId = model.EvcilHayvanId;

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Index), new { evcilHayvanId = mevcut.EvcilHayvanId });
        }

        // POST: /AsiKaydi/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit == null) return NotFound();

            if (!IsStaff() && kayit.EvcilHayvan?.SahipId != userId)
                return Forbid();

            var hayvanId = kayit.EvcilHayvanId;
            _context.AsiKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index), new { evcilHayvanId = hayvanId });
        }

        private void TarihKurallariniDogrula(AsiKaydiFormViewModel model)
        {
            if (model.YapildigiTarih.Date > DateTime.Today.AddDays(1))
            {
                ModelState.AddModelError("YapildigiTarih", "Yapıldığı tarih gelecekte olamaz.");
            }

            if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value.Date < model.YapildigiTarih.Date)
            {
                ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.");
            }
        }

        private async Task HayvanListesiniYukleAsync(int? seciliId = null)
        {
            var userId = GetCurrentUserId();
            var sorgu = _context.EvcilHayvanlar.AsNoTracking().Include(h => h.Sahip).AsQueryable();

            if (!IsStaff())
                sorgu = sorgu.Where(h => h.SahipId == userId);

            var liste = await sorgu.OrderBy(h => h.Ad).ToListAsync();
            var items = liste.Select(h => new
            {
                h.Id,
                Gorunum = IsStaff()
                    ? $"{h.Ad} ({h.Tur} • Sahip: {h.Sahip?.AdSoyad})"
                    : $"{h.Ad} ({h.Tur} / {h.Irk})"
            });

            ViewBag.Hayvanlar = new SelectList(items, "Id", "Gorunum", seciliId);
        }
    }
}