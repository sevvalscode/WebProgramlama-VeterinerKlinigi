using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = KlinikSabitleri.RolAdmin)]
    public class KlinikController : Controller
    {
        private readonly AppDbContext _context;

        public KlinikController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (klinik == null)
            {
                klinik = new Klinik { Ad = KlinikSabitleri.VarsayilanKlinikAd };
                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();
            }

            return View(FormaDonustur(klinik));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(KlinikFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var klinik = await _context.Klinikler.FindAsync(model.Id);
            if (klinik == null)
                return NotFound();

            klinik.Ad = model.Ad;
            klinik.Adres = model.Adres;
            klinik.Telefon = model.Telefon;
            klinik.AcilisSaati = model.AcilisSaati;
            klinik.KapanisSaati = model.KapanisSaati;

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Klinik bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        private static KlinikFormViewModel FormaDonustur(Klinik klinik)
        {
            return new KlinikFormViewModel
            {
                Id = klinik.Id,
                Ad = klinik.Ad,
                Adres = klinik.Adres,
                Telefon = klinik.Telefon,
                AcilisSaati = klinik.AcilisSaati,
                KapanisSaati = klinik.KapanisSaati
            };
        }
    }
}
