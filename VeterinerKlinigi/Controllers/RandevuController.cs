using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IKlinikServisi _klinikServisi;
        private readonly IRandevuServisi _randevuServisi;

        public RandevuController(AppDbContext context, IKlinikServisi klinikServisi, IRandevuServisi randevuServisi)
        {
            _context = context;
            _klinikServisi = klinikServisi;
            _randevuServisi = randevuServisi;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        // GET: /Randevu
        public async Task<IActionResult> Index(RandevuDurumu? durum)
        {
            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);
            var randevular = await _randevuServisi.GetGorunumAsync(GetCurrentUserId(), isAdmin, durum);
            ViewBag.SeciliDurum = durum;
            return View(randevular);
        }

        // GET: /Randevu/Create
        [Authorize(Roles = KlinikSabitleri.RollerUyeAdmin)]
        public async Task<IActionResult> Create(int? hizmetId, int? evcilHayvanId)
        {
            var userId = GetCurrentUserId();
            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);
            var hayvanSayisi = isAdmin
                ? await _context.EvcilHayvanlar.CountAsync()
                : await _context.EvcilHayvanlar.CountAsync(h => h.SahipId == userId);

            if (!isAdmin && hayvanSayisi == 0)
            {
                TempData["Hata"] = "Randevu oluşturabilmek için önce en az bir evcil hayvan eklemelisiniz.";
                return RedirectToAction("Create", "EvcilHayvan");
            }

            var yarinaAl = DateTime.Today.AddDays(1);
            if (yarinaAl.DayOfWeek == DayOfWeek.Saturday) yarinaAl = yarinaAl.AddDays(2);
            if (yarinaAl.DayOfWeek == DayOfWeek.Sunday) yarinaAl = yarinaAl.AddDays(1);

            var model = new RandevuOlusturViewModel
            {
                HizmetId = hizmetId ?? 0,
                EvcilHayvanId = evcilHayvanId ?? 0,
                Tarih = yarinaAl
            };

            await SecimListeleriniYukleAsync(model.EvcilHayvanId, model.HizmetId, null);
            return View(model);
        }

        // POST: /Randevu/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = KlinikSabitleri.RollerUyeAdmin)]
        public async Task<IActionResult> Create(RandevuOlusturViewModel model)
        {
            var userId = GetCurrentUserId();
            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);

            if (isAdmin && model.YeniHastaKaydi)
                ModelState.Remove(nameof(model.EvcilHayvanId));

            if (ModelState.IsValid)
            {
                var sonuc = await _randevuServisi.OlusturAsync(model, userId, isAdmin);
                foreach (var hata in sonuc.AlanHatalari)
                    ModelState.AddModelError(hata.Alan, hata.Mesaj);

                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Index));
                }
            }

            await SecimListeleriniYukleAsync(model.EvcilHayvanId, model.HizmetId, model.SahipId);
            return View(model);
        }

        // POST: /Randevu/IptalEt/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var sonuc = await _randevuServisi.IptalEtAsync(id, GetCurrentUserId(), User.IsInRole(KlinikSabitleri.RolAdmin));

            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Yetkisiz) return Forbid();

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // AJAX GET: /Randevu/GetUygunHekimVeSaatler?hizmetId=1&tarih=2026-12-08
        [HttpGet]
        public async Task<IActionResult> GetUygunHekimVeSaatler(int hizmetId, DateTime tarih)
        {
            var sonuc = await _klinikServisi.GetUygunSaatlerAsync(hizmetId, tarih);
            if (!sonuc.Basarili)
            {
                return Json(new { basarili = false, mesaj = sonuc.Mesaj, hekimler = Array.Empty<object>() });
            }

            return Json(new { basarili = true, hekimler = sonuc.Hekimler });
        }

        private async Task SecimListeleriniYukleAsync(int seciliHayvanId, int seciliHizmetId, string? seciliSahipId)
        {
            var userId = GetCurrentUserId();
            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);
            var hayvanSorgu = _context.EvcilHayvanlar.AsNoTracking().Include(h => h.Sahip).AsQueryable();
            if (!isAdmin)
                hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == userId);

            var hayvanlar = await hayvanSorgu.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar.Select(h => new
            {
                h.Id,
                Ad = isAdmin ? $"{h.Ad} ({h.Tur} • {h.Sahip?.AdSoyad})" : $"{h.Ad} ({h.Tur} / {h.Irk})"
            }), "Id", "Ad", seciliHayvanId);

            var hizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hizmetler = new SelectList(hizmetler.Select(h => new
            {
                h.Id,
                Ad = $"{h.Ad} ({h.SureDakika} dk • ₺{h.Ucret:N0})"
            }), "Id", "Ad", seciliHizmetId);

            if (isAdmin)
            {
                var uyeler = await _context.Users.AsNoTracking().OrderBy(u => u.AdSoyad).ToListAsync();
                ViewBag.Uyeler = new SelectList(uyeler.Select(u => new
                {
                    u.Id,
                    Ad = $"{u.AdSoyad} ({u.Email})"
                }), "Id", "Ad", seciliSahipId);
            }
        }
    }
}
