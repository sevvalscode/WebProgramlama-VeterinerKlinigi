using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Veteriner,Admin")]
    public class VeterinerPanelController : Controller
    {
        private readonly AppDbContext _context;

        public VeterinerPanelController(AppDbContext context)
        {
            _context = context;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private async Task<Veteriner?> GetCurrentVeterinerAsync()
        {
            var userId = GetCurrentUserId();
            return await _context.Veterinerler
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.User != null && v.User.Id == userId);
        }

        // GET: /VeterinerPanel
        public async Task<IActionResult> Index(RandevuDurumu? durum, DateTime? tarih)
        {
            var vet = await GetCurrentVeterinerAsync();
            if (!User.IsInRole("Admin") && vet == null)
            {
                TempData["Hata"] = "Hesabınıza tanımlı bir veteriner hekim profili bulunamadı.";
                return View(new List<Randevu>());
            }

            var temelSorgu = _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .AsQueryable();

            if (!User.IsInRole("Admin") && vet != null)
            {
                temelSorgu = temelSorgu.Where(r => r.VeterinerId == vet.Id);
            }

            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);

            ViewBag.HekimAdi = vet?.User?.AdSoyad ?? "Yönetici Görünümü";
            ViewBag.Uzmanlik = vet?.UzmanlikAlani ?? "Tüm Hekimler";
            ViewBag.CalismaSaatleri = vet != null
                ? $"{vet.MusaitlikBaslangic:hh\\:mm} – {vet.MusaitlikBitis:hh\\:mm}"
                : "Klinik Geneli";
            ViewBag.BugunSayisi = await temelSorgu.CountAsync(r =>
                r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin &&
                r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);
            ViewBag.BekleyenSayisi = await temelSorgu.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
            ViewBag.OnayliSayisi = await temelSorgu.CountAsync(r => r.Durum == RandevuDurumu.Onaylandi);
            ViewBag.TamamlananSayisi = await temelSorgu.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi);

            var filtreliSorgu = temelSorgu;
            if (durum.HasValue)
                filtreliSorgu = filtreliSorgu.Where(r => r.Durum == durum.Value);

            if (tarih.HasValue)
            {
                var secilen = tarih.Value.Date;
                var ertesi = secilen.AddDays(1);
                filtreliSorgu = filtreliSorgu.Where(r => r.BaslangicZamani >= secilen && r.BaslangicZamani < ertesi);
            }

            ViewBag.SeciliDurum = durum;
            ViewBag.SeciliTarih = tarih?.ToString("yyyy-MM-dd");

            var liste = await filtreliSorgu
                .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : (r.Durum == RandevuDurumu.Onaylandi ? 1 : 2))
                .ThenBy(r => r.BaslangicZamani)
                .ToListAsync();

            return View(liste);
        }

        // POST: /VeterinerPanel/Onayla/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (!await YetkiliMiAsync(randevu))
                return Forbid();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Randevu onaylandı ve hasta takviminize eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /VeterinerPanel/Reddet/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (!await YetkiliMiAsync(randevu))
                return Forbid();

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            {
                TempData["Hata"] = "Tamamlanmış veya iptal edilmiş randevular reddedilemez.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Randevu reddedildi ve ilgili saat dilimi yeniden boşa çıkarıldı.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /VeterinerPanel/Muayene/5
        [HttpGet]
        public async Task<IActionResult> Muayene(int id)
        {
            var randevu = await RandevuDetayGetirAsync(id);
            if (randevu == null) return NotFound();

            if (!await YetkiliMiAsync(randevu))
                return Forbid();

            if (randevu.Durum == RandevuDurumu.Reddedildi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                TempData["Hata"] = "Reddedilmiş veya iptal edilmiş randevular için muayene kaydı girilemez.";
                return RedirectToAction(nameof(Index));
            }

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

            var randevu = await RandevuDetayGetirAsync(id);
            if (randevu == null) return NotFound();

            if (!await YetkiliMiAsync(randevu))
                return Forbid();

            if (randevu.Durum == RandevuDurumu.Reddedildi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                TempData["Hata"] = "Bu randevunun durumu muayene kaydı girmeye uygun değil.";
                return RedirectToAction(nameof(Index));
            }

            if (model.AsiEklendiMi && string.IsNullOrWhiteSpace(model.YeniAsiAdi))
            {
                ModelState.AddModelError("YeniAsiAdi", "Aşı seçeneği işaretlendiğinde aşı adı girilmelidir.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Randevu = randevu;
                return View(model);
            }

            randevu.MuayeneNotu = model.MuayeneNotu.Trim();
            randevu.Durum = RandevuDurumu.Tamamlandi;

            if (model.AsiEklendiMi && !string.IsNullOrWhiteSpace(model.YeniAsiAdi))
            {
                _context.AsiKayitlari.Add(new AsiKaydi
                {
                    EvcilHayvanId = randevu.EvcilHayvanId,
                    AsiAdi = model.YeniAsiAdi.Trim(),
                    YapildigiTarih = DateTime.Today,
                    SonrakiDozTarihi = model.SonrakiDozTarihi?.Date
                });
            }

            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{randevu.EvcilHayvan?.Ad} için muayene notu kaydedildi ve randevu tamamlandı.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> YetkiliMiAsync(Randevu randevu)
        {
            if (User.IsInRole("Admin")) return true;
            var vet = await GetCurrentVeterinerAsync();
            return vet != null && randevu.VeterinerId == vet.Id;
        }

        private async Task<Randevu?> RandevuDetayGetirAsync(int id)
        {
            return await _context.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .FirstOrDefaultAsync(r => r.Id == id);
        }
    }
}