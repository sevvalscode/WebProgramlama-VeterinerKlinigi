using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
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

        public RandevuController(AppDbContext context, IKlinikServisi klinikServisi)
        {
            _context = context;
            _klinikServisi = klinikServisi;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        // GET: /Randevu
        public async Task<IActionResult> Index(RandevuDurumu? durum)
        {
            var userId = GetCurrentUserId();
            var sorgu = _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId);
            }

            if (durum.HasValue)
            {
                sorgu = sorgu.Where(r => r.Durum == durum.Value);
            }

            ViewBag.SeciliDurum = durum;

            var randevular = await sorgu
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();

            return View(randevular);
        }

        // GET: /Randevu/Create
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Create(int? hizmetId, int? evcilHayvanId)
        {
            var userId = GetCurrentUserId();
            var isAdmin = User.IsInRole("Admin");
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

            await SecimListeleriniYukleAsync(model.EvcilHayvanId, model.HizmetId);
            return View(model);
        }

        // POST: /Randevu/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Create(
            RandevuOlusturViewModel model,
            bool yeniHastaKaydi = false,
            string? sahipId = null,
            bool yeniSahipOlustur = false,
            string? yeniSahipAdSoyad = null,
            string? yeniSahipEmail = null,
            string? yeniHayvanAd = null,
            string? yeniHayvanTur = null,
            string? yeniHayvanIrk = null)
        {
            var userId = GetCurrentUserId();
            var isAdmin = User.IsInRole("Admin");

            if (isAdmin && yeniHastaKaydi)
            {
                ModelState.Remove(nameof(model.EvcilHayvanId));

                if (string.IsNullOrWhiteSpace(yeniHayvanAd))
                    ModelState.AddModelError(string.Empty, "Yeni hasta adı zorunludur.");

                if (string.IsNullOrWhiteSpace(yeniHayvanTur))
                    ModelState.AddModelError(string.Empty, "Yeni hasta türü zorunludur.");

                string? secilenSahipId = sahipId;

                if (yeniSahipOlustur)
                {
                    if (string.IsNullOrWhiteSpace(yeniSahipAdSoyad) || string.IsNullOrWhiteSpace(yeniSahipEmail))
                    {
                        ModelState.AddModelError(string.Empty, "Yeni sahip için Ad Soyad ve E-posta alanları zorunludur.");
                    }
                    else
                    {
                        var userManager = HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ApplicationUser>>();
                        var mevcutKullanici = await userManager.FindByEmailAsync(yeniSahipEmail.Trim());
                        if (mevcutKullanici != null)
                        {
                            secilenSahipId = mevcutKullanici.Id;
                        }
                        else
                        {
                            var yeniUser = new ApplicationUser
                            {
                                UserName = yeniSahipEmail.Trim(),
                                Email = yeniSahipEmail.Trim(),
                                AdSoyad = yeniSahipAdSoyad.Trim(),
                                EmailConfirmed = true
                            };
                            var createRes = await userManager.CreateAsync(yeniUser, "PatiVet123!");
                            if (createRes.Succeeded)
                            {
                                await userManager.AddToRoleAsync(yeniUser, "Uye");
                                secilenSahipId = yeniUser.Id;
                            }
                            else
                            {
                                foreach (var err in createRes.Errors)
                                    ModelState.AddModelError(string.Empty, err.Description);
                            }
                        }
                    }
                }
                else if (string.IsNullOrWhiteSpace(secilenSahipId))
                {
                    secilenSahipId = userId;
                }

                if (!TimeSpan.TryParse(model.SecilenSaat, out var saatYeni))
                {
                    ModelState.AddModelError("SecilenSaat", "Lütfen müsait bir saat dilimi seçiniz.");
                }

                if (ModelState.IsValid && !string.IsNullOrWhiteSpace(secilenSahipId))
                {
                    var yeniHayvan = new EvcilHayvan
                    {
                        Ad = yeniHayvanAd!.Trim(),
                        Tur = yeniHayvanTur!.Trim(),
                        Irk = string.IsNullOrWhiteSpace(yeniHayvanIrk) ? "Belirtilmedi" : yeniHayvanIrk.Trim(),
                        SahipId = secilenSahipId
                    };

                    _context.EvcilHayvanlar.Add(yeniHayvan);
                    await _context.SaveChangesAsync();

                    var baslangicZamaniYeni = model.Tarih.Date.Add(saatYeni);
                    var sonucYeni = await _klinikServisi.RandevuOlusturAsync(
                        secilenSahipId,
                        yeniHayvan.Id,
                        model.VeterinerId,
                        model.HizmetId,
                        baslangicZamaniYeni);

                    if (sonucYeni.Basarili)
                    {
                        TempData["Basari"] = $"Yeni hasta ({yeniHayvan.Ad}) ve randevu başarıyla oluşturuldu.";
                        return RedirectToAction(nameof(Index));
                    }

                    _context.EvcilHayvanlar.Remove(yeniHayvan);
                    await _context.SaveChangesAsync();
                    ModelState.AddModelError(string.Empty, sonucYeni.Mesaj);
                }

                ViewBag.YeniHastaKaydi = true;
                ViewBag.YeniSahipOlustur = yeniSahipOlustur;
                ViewBag.SeciliSahipId = sahipId;
                ViewBag.YeniSahipAdSoyad = yeniSahipAdSoyad;
                ViewBag.YeniSahipEmail = yeniSahipEmail;
                ViewBag.YeniHayvanAd = yeniHayvanAd;
                ViewBag.YeniHayvanTur = yeniHayvanTur;
                ViewBag.YeniHayvanIrk = yeniHayvanIrk;
                await SecimListeleriniYukleAsync(model.EvcilHayvanId, model.HizmetId);
                return View(model);
            }

            string hedefSahipId = userId;
            if (isAdmin)
            {
                var hayvan = await _context.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == model.EvcilHayvanId);
                if (hayvan != null)
                    hedefSahipId = hayvan.SahipId;
            }

            if (!TimeSpan.TryParse(model.SecilenSaat, out var saat))
            {
                ModelState.AddModelError("SecilenSaat", "Lütfen müsait bir saat dilimi seçiniz.");
            }

            if (ModelState.IsValid)
            {
                var baslangicZamani = model.Tarih.Date.Add(saat);
                var sonuc = await _klinikServisi.RandevuOlusturAsync(
                    hedefSahipId,
                    model.EvcilHayvanId,
                    model.VeterinerId,
                    model.HizmetId,
                    baslangicZamani);

                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            }

            await SecimListeleriniYukleAsync(model.EvcilHayvanId, model.HizmetId);
            return View(model);
        }
        // POST: /Randevu/IptalEt/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var userId = GetCurrentUserId();
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.EvcilHayvan?.SahipId != userId)
                return Forbid();

            if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.Reddedildi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                TempData["Hata"] = "Tamamlanmış, reddedilmiş veya zaten iptal edilmiş randevular değiştirilemez.";
                return RedirectToAction(nameof(Index));
            }

            if (randevu.BaslangicZamani <= DateTime.Now)
            {
                TempData["Hata"] = "Başlangıç saati geçmiş randevular iptal edilemez.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Randevunuz iptal edildi ve ilgili saat dilimi yeniden boşa çıkarıldı.";
            return RedirectToAction(nameof(Index));
        }

        // AJAX GET: /Randevu/GetUygunHekimVeSaatler?hizmetId=1&tarih=2026-12-08
        [HttpGet]
        public async Task<IActionResult> GetUygunHekimVeSaatler(int hizmetId, DateTime tarih)
        {
            if (hizmetId <= 0)
                return Json(new { basarili = false, mesaj = "Lütfen önce bir hizmet seçiniz.", hekimler = Array.Empty<object>() });

            if (tarih.Date < DateTime.Today)
                return Json(new { basarili = false, mesaj = "Geçmiş bir tarih seçilemez.", hekimler = Array.Empty<object>() });

            if (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                return Json(new { basarili = false, mesaj = "Kliniğimiz yalnızca hafta içi (09:00 – 18:00) hizmet vermektedir.", hekimler = Array.Empty<object>() });

            var sonuclar = await _klinikServisi.GetUygunSaatlerAsync(hizmetId, tarih.Date);
            return Json(new { basarili = true, hekimler = sonuclar });
        }

        private async Task SecimListeleriniYukleAsync(int seciliHayvanId, int seciliHizmetId)
        {
            var userId = GetCurrentUserId();
            var hayvanSorgu = _context.EvcilHayvanlar.AsNoTracking().Include(h => h.Sahip).AsQueryable();
            if (!User.IsInRole("Admin"))
                hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == userId);

            var hayvanlar = await hayvanSorgu.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar.Select(h => new
            {
                h.Id,
                Ad = User.IsInRole("Admin") ? $"{h.Ad} ({h.Tur} • {h.Sahip?.AdSoyad})" : $"{h.Ad} ({h.Tur} / {h.Irk})"
            }), "Id", "Ad", seciliHayvanId);

            var hizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hizmetler = new SelectList(hizmetler.Select(h => new
            {
                h.Id,
                Ad = $"{h.Ad} ({h.SureDakika} dk • ₺{h.Ucret:N0})"
            }), "Id", "Ad", seciliHizmetId);

            if (User.IsInRole("Admin"))
            {
                var uyeler = await _context.Users.AsNoTracking().OrderBy(u => u.AdSoyad).ToListAsync();
                ViewBag.Uyeler = new SelectList(uyeler.Select(u => new
                {
                    u.Id,
                    Ad = $"{u.AdSoyad} ({u.Email})"
                }), "Id", "Ad", ViewBag.SeciliSahipId as string);
            }
        }
    }
}