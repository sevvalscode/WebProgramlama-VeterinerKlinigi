using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .ToListAsync();

            return View(veterinerler);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
            return View(new VeterinerFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinerFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Sifre))
                ModelState.AddModelError("Sifre", "Yeni veteriner hesabı için şifre zorunludur.");

            if (model.MusaitlikBitis <= model.MusaitlikBaslangic)
                ModelState.AddModelError("MusaitlikBitis", "Bitiş saati başlangıç saatinden sonra olmalıdır.");

            if (!ModelState.IsValid)
            {
                ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
                return View(model);
            }

            var yeniUser = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                AdSoyad = model.AdSoyad,
                EmailConfirmed = true
            };

            var userSonuc = await _userManager.CreateAsync(yeniUser, model.Sifre!);
            if (!userSonuc.Succeeded)
            {
                foreach (var hata in userSonuc.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);

                ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
                return View(model);
            }

            await _userManager.AddToRoleAsync(yeniUser, "Veteriner");

            var veteriner = new Veteriner
            {
                UserId = yeniUser.Id,
                UzmanlikAlani = model.UzmanlikAlani,
                MusaitlikBaslangic = model.MusaitlikBaslangic,
                MusaitlikBitis = model.MusaitlikBitis
            };

            foreach (var hizmetId in model.SecilenHizmetIdler)
                veteriner.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = hizmetId });

            _context.Veterinerler.Add(veteriner);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"Dr. {model.AdSoyad} sisteme başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return NotFound();

            var model = new VeterinerFormViewModel
            {
                Id = veteriner.Id,
                AdSoyad = veteriner.User?.AdSoyad ?? "",
                Email = veteriner.User?.Email ?? "",
                UzmanlikAlani = veteriner.UzmanlikAlani,
                MusaitlikBaslangic = veteriner.MusaitlikBaslangic,
                MusaitlikBitis = veteriner.MusaitlikBitis,
                SecilenHizmetIdler = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList()
            };

            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            if (model.MusaitlikBitis <= model.MusaitlikBaslangic)
                ModelState.AddModelError("MusaitlikBitis", "Bitiş saati başlangıç saatinden sonra olmalıdır.");

            if (!ModelState.IsValid)
            {
                ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
                return View(model);
            }

            var veteriner = await _context.Veterinerler
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return NotFound();

            veteriner.UzmanlikAlani = model.UzmanlikAlani;
            veteriner.MusaitlikBaslangic = model.MusaitlikBaslangic;
            veteriner.MusaitlikBitis = model.MusaitlikBitis;

            if (veteriner.User != null)
            {
                veteriner.User.AdSoyad = model.AdSoyad;
                veteriner.User.Email = model.Email;
                veteriner.User.UserName = model.Email;
                await _userManager.UpdateAsync(veteriner.User);
            }

            veteriner.VeterinerHizmetler.Clear();
            foreach (var hizmetId in model.SecilenHizmetIdler)
            {
                veteriner.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = veteriner.Id,
                    HizmetId = hizmetId
                });
            }

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Veteriner hekim bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Randevular)
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return NotFound();

            if (veteriner.Randevular.Any())
            {
                TempData["Hata"] = "Üzerinde randevu kaydı bulunan veteriner hekim silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var user = veteriner.User;
            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();

            if (user != null)
                await _userManager.DeleteAsync(user);

            TempData["Basari"] = "Veteriner hekim kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}