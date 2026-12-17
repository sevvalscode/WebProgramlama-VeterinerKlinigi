using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class ProfilController : Controller
    {
              private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly AppDbContext _context;
        private readonly IMcpTokenService _mcpTokenService;

        public ProfilController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AppDbContext context,
            IMcpTokenService mcpTokenService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _mcpTokenService = mcpTokenService;
        }


        // GET: /Profil
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var model = await ModelHazirlaAsync(user);
            return View(model);
        }

        // POST: /Profil
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfilViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            bool veterinerMi = User.IsInRole(KlinikSabitleri.RolVeteriner);
            Veteriner? vet = null;

            if (veterinerMi)
            {
                vet = await _context.Veterinerler
                    .Include(v => v.VeterinerHizmetler)
                        .ThenInclude(vh => vh.Hizmet)
                    .FirstOrDefaultAsync(v => v.User != null && v.User.Id == user.Id);

                if (string.IsNullOrWhiteSpace(model.UzmanlikAlani))
                {
                    ModelState.AddModelError("UzmanlikAlani", "Uzmanlık alanı boş bırakılamaz.");
                }
                if (!model.MusaitlikBaslangic.HasValue || !model.MusaitlikBitis.HasValue)
                {
                    ModelState.AddModelError("MusaitlikBaslangic", "Çalışma başlangıç ve bitiş saatleri zorunludur.");
                }
                else if (model.MusaitlikBitis.Value <= model.MusaitlikBaslangic.Value)
                {
                    ModelState.AddModelError("MusaitlikBitis", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
                }
            }

            if (!string.IsNullOrWhiteSpace(model.YeniSifre) && string.IsNullOrWhiteSpace(model.MevcutSifre))
            {
                ModelState.AddModelError("MevcutSifre", "Şifrenizi değiştirmek için mevcut şifrenizi girmelisiniz.");
            }

            if (!ModelState.IsValid)
            {
                model.Email = user.Email ?? "";
                model.VeterinerMi = veterinerMi;
                model.RolAdi = RolEtiketiGetir();
                model.VerdigiHizmetler = vet?.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList() ?? new List<string>();
                return View(model);
            }

            user.AdSoyad = model.AdSoyad.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var err in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, err.Description);

                model.Email = user.Email ?? "";
                model.VeterinerMi = veterinerMi;
                model.RolAdi = RolEtiketiGetir();
                return View(model);
            }

            if (veterinerMi && vet != null && model.MusaitlikBaslangic.HasValue && model.MusaitlikBitis.HasValue)
            {
                vet.UzmanlikAlani = model.UzmanlikAlani!.Trim();
                vet.MusaitlikBaslangic = model.MusaitlikBaslangic.Value;
                vet.MusaitlikBitis = model.MusaitlikBitis.Value;
                await _context.SaveChangesAsync();
            }

            if (!string.IsNullOrWhiteSpace(model.YeniSifre) && !string.IsNullOrWhiteSpace(model.MevcutSifre))
            {
                var passResult = await _userManager.ChangePasswordAsync(user, model.MevcutSifre, model.YeniSifre);
                if (!passResult.Succeeded)
                {
                    foreach (var err in passResult.Errors)
                        ModelState.AddModelError(string.Empty, err.Description);

                    model.Email = user.Email ?? "";
                    model.VeterinerMi = veterinerMi;
                    model.RolAdi = RolEtiketiGetir();
                    return View(model);
                }
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Basari"] = "Profil bilgileriniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<ProfilViewModel> ModelHazirlaAsync(ApplicationUser user)
        {
            bool veterinerMi = User.IsInRole(KlinikSabitleri.RolVeteriner);
            Veteriner? vet = null;

            if (veterinerMi)
            {
                vet = await _context.Veterinerler
                    .AsNoTracking()
                    .Include(v => v.VeterinerHizmetler)
                        .ThenInclude(vh => vh.Hizmet)
                    .FirstOrDefaultAsync(v => v.User != null && v.User.Id == user.Id);
            }

            return new ProfilViewModel
            {
                AdSoyad = user.AdSoyad,
                Email = user.Email ?? "",
                Telefon = user.PhoneNumber,
                RolAdi = RolEtiketiGetir(),
                VeterinerMi = veterinerMi && vet != null,
                UzmanlikAlani = vet?.UzmanlikAlani,
                MusaitlikBaslangic = vet?.MusaitlikBaslangic,
                MusaitlikBitis = vet?.MusaitlikBitis,
                VerdigiHizmetler = vet?.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList() ?? new List<string>()
            };
        }
        // POST: /Profil/McpTokenOlustur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> McpTokenOlustur()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            TempData["McpToken"] = _mcpTokenService.TokenOlustur(
                user.Id,
                TimeSpan.FromHours(VeterinerKlinigi.Constants.KlinikSabitleri.McpTokenGecerlilikSaat));
            TempData["Basari"] = "24 saat geçerli kişisel MCP erişim anahtarınız oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        private string RolEtiketiGetir()
        {
            if (User.IsInRole(KlinikSabitleri.RolAdmin)) return "Klinik Yöneticisi (Admin)";
            if (User.IsInRole(KlinikSabitleri.RolVeteriner)) return "Veteriner Hekim";
            return "Evcil Hayvan Sahibi";
        }
    }
}