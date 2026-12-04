using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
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
                klinik = new Klinik { Ad = "PatiVet Veteriner Kliniði" };
                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();
            }
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(Klinik model)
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
            TempData["Basari"] = "Klinik bilgileri baþarýyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
