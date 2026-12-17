using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = KlinikSabitleri.RollerVeterinerAdmin)]
    public class VeterinerPanelController : Controller
    {
        private readonly IRandevuServisi _randevuServisi;
        private readonly IVeterinerServisi _veterinerServisi;

        public VeterinerPanelController(IRandevuServisi randevuServisi, IVeterinerServisi veterinerServisi)
        {
            _randevuServisi = randevuServisi;
            _veterinerServisi = veterinerServisi;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private async Task<int?> GetAktifVeterinerIdAsync(bool isAdmin)
        {
            if (isAdmin) return null;
            var vet = await _veterinerServisi.GetByUserIdAsync(GetCurrentUserId());
            return vet?.Id;
        }

        // GET: /VeterinerPanel
        public async Task<IActionResult> Index(RandevuDurumu? durum, DateTime? tarih)
        {
            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);
            var vet = await _veterinerServisi.GetByUserIdAsync(GetCurrentUserId());

            if (!isAdmin && vet == null)
            {
                TempData["Hata"] = "Hesabınıza tanımlı bir veteriner hekim profili bulunamadı.";
                return View(new List<Randevu>());
            }

            var veri = await _randevuServisi.GetHekimPaneliAsync(vet?.Id, isAdmin, durum, tarih);

            ViewBag.HekimAdi = vet?.User?.AdSoyad ?? "Yönetici Görünümü";
            ViewBag.Uzmanlik = vet?.UzmanlikAlani ?? "Tüm Hekimler";
            ViewBag.CalismaSaatleri = vet != null
                ? $"{vet.MusaitlikBaslangic:hh\\:mm} – {vet.MusaitlikBitis:hh\\:mm}"
                : "Klinik Geneli";
            ViewBag.BugunSayisi = veri.BugunSayisi;
            ViewBag.BekleyenSayisi = veri.BekleyenSayisi;
            ViewBag.OnayliSayisi = veri.OnayliSayisi;
            ViewBag.TamamlananSayisi = veri.TamamlananSayisi;
            ViewBag.SeciliDurum = durum;
            ViewBag.SeciliTarih = tarih?.ToString("yyyy-MM-dd");

            return View(veri.Randevular);
        }

        // POST: /VeterinerPanel/Onayla/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);
            var vetId = await GetAktifVeterinerIdAsync(isAdmin);
            var sonuc = await _randevuServisi.OnaylaAsync(id, vetId, isAdmin);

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

        // POST: /VeterinerPanel/Reddet/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id)
        {
            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);
            var vetId = await GetAktifVeterinerIdAsync(isAdmin);
            var sonuc = await _randevuServisi.ReddetAsync(id, vetId, isAdmin);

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

        // GET: /VeterinerPanel/Muayene/5
        [HttpGet]
        public async Task<IActionResult> Muayene(int id)
        {
            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);
            var vetId = await GetAktifVeterinerIdAsync(isAdmin);
            var sonuc = await _randevuServisi.MuayeneFormuGetirAsync(id, vetId, isAdmin);

            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Yetkisiz) return Forbid();
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.HataMesaji;
                return RedirectToAction(nameof(Index));
            }

            var randevu = sonuc.Randevu!;
            ViewBag.Randevu = randevu;
            return View(new MuayeneTamamlaViewModel
            {
                RandevuId = randevu.Id,
                MuayeneNotu = randevu.MuayeneNotu ?? string.Empty,
                SonrakiDozTarihi = DateTime.Today.AddYears(1)
            });
        }

        // POST: /VeterinerPanel/Muayene/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Muayene(int id, MuayeneTamamlaViewModel model)
        {
            if (id != model.RandevuId) return BadRequest();

            var isAdmin = User.IsInRole(KlinikSabitleri.RolAdmin);
            var vetId = await GetAktifVeterinerIdAsync(isAdmin);
            var sonuc = await _randevuServisi.MuayeneTamamlaAsync(id, model, vetId, isAdmin, ModelState.IsValid);

            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Yetkisiz) return Forbid();

            foreach (var hata in sonuc.AlanHatalari)
                ModelState.AddModelError(hata.Alan, hata.Mesaj);

            if (!sonuc.Basarili)
            {
                if (sonuc.FormuYenidenGoster)
                {
                    ViewBag.Randevu = sonuc.Randevu;
                    return View(model);
                }

                TempData["Hata"] = sonuc.HataMesaji;
                return RedirectToAction(nameof(Index));
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
    }
}
