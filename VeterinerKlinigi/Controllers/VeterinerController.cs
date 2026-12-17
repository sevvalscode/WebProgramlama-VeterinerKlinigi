using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = KlinikSabitleri.RolAdmin)]
    public class VeterinerController : Controller
    {
        private readonly IVeterinerServisi _veterinerServisi;

        public VeterinerController(IVeterinerServisi veterinerServisi)
        {
            _veterinerServisi = veterinerServisi;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _veterinerServisi.GetVeterinerlerAsync();
            return View(veterinerler);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Hizmetler = await _veterinerServisi.GetHizmetSecenekleriAsync();
            return View(new VeterinerFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinerFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                var sonuc = await _veterinerServisi.OlusturAsync(model);
                foreach (var hata in sonuc.AlanHatalari)
                    ModelState.AddModelError(hata.Alan, hata.Mesaj);

                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Index));
                }
            }

            ViewBag.Hizmetler = await _veterinerServisi.GetHizmetSecenekleriAsync();
            return View(model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var model = await _veterinerServisi.GetFormAsync(id);
            if (model == null) return NotFound();

            ViewBag.Hizmetler = await _veterinerServisi.GetHizmetSecenekleriAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                var sonuc = await _veterinerServisi.GuncelleAsync(id, model);
                if (sonuc.Bulunamadi) return NotFound();

                foreach (var hata in sonuc.AlanHatalari)
                    ModelState.AddModelError(hata.Alan, hata.Mesaj);

                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Index));
                }
            }

            ViewBag.Hizmetler = await _veterinerServisi.GetHizmetSecenekleriAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var sonuc = await _veterinerServisi.SilAsync(id);
            if (sonuc.Bulunamadi) return NotFound();

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = string.IsNullOrWhiteSpace(sonuc.Mesaj)
                    ? "Veteriner hekim kaydı silinemedi."
                    : sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
    }
}
