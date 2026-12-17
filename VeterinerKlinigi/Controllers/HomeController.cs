using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IKlinikServisi _klinikServisi;

        public HomeController(AppDbContext context, IKlinikServisi klinikServisi)
        {
            _context = context;
            _klinikServisi = klinikServisi;
        }

        public async Task<IActionResult> Index()
        {
            var hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.Id)
                .ToListAsync();

            ViewBag.Klinik = await _klinikServisi.GetKlinikAsync();

            return View(hizmetler);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
