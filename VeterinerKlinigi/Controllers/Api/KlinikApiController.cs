using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api")]
    [Produces("application/json")]
    public class KlinikApiController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IKlinikServisi _klinikServisi;

        public KlinikApiController(AppDbContext context, IKlinikServisi klinikServisi)
        {
            _context = context;
            _klinikServisi = klinikServisi;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        // 1. GET /api/klinik/hizmetler (Herkese Acik - Veri Minimizasyonu ile Hizmet Listesi)
        [HttpGet("klinik/hizmetler")]
        [AllowAnonymous]
        public async Task<ActionResult<List<HizmetDto>>> GetHizmetler()
        {
            var hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToListAsync();

            return Ok(hizmetler);
        }

        // 2. GET /api/klinik/musait-saatler?hizmetId=1&tarih=2026-12-14
        [HttpGet("klinik/musait-saatler")]
        [AllowAnonymous]
        public async Task<IActionResult> GetMusaitSaatler([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
        {
            if (hizmetId <= 0)
                return BadRequest(new { basarili = false, mesaj = "Geçerli bir hizmetId parametresi giriniz." });

            var hedefTarih = (tarih ?? DateTime.Today.AddDays(1)).Date;
            if (hedefTarih < DateTime.Today)
                return BadRequest(new { basarili = false, mesaj = "Geçmiş bir tarih sorgulanamaz." });

            if (hedefTarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                return Ok(new { basarili = false, mesaj = "Kliniğimiz hafta sonu kapalıdır (Hafta içi 09:00 – 18:00).", hekimler = Array.Empty<object>() });

            var sonuclar = await _klinikServisi.GetUygunSaatlerAsync(hizmetId, hedefTarih);
            return Ok(new { basarili = true, tarih = hedefTarih.ToString("yyyy-MM-dd"), hekimler = sonuclar });
        }

        // 3. GET /api/klinik/uzman-oner?belirtiler=kusma+ve+halsizlik&tarih=2026-12-14
        [HttpGet("klinik/uzman-oner")]
        [AllowAnonymous]
        public async Task<ActionResult<UzmanOneriSonucu>> UzmanOner([FromQuery] string belirtiler, [FromQuery] DateTime? tarih)
        {
            if (string.IsNullOrWhiteSpace(belirtiler) || belirtiler.Length > 300)
                return BadRequest(new { basarili = false, mesaj = "Belirtiler alanı 1 ile 300 karakter arasında olmalıdır." });

            var hedefTarih = (tarih ?? DateTime.Today.AddDays(1)).Date;
            var sonuc = await _klinikServisi.UzmanOnerAsync(belirtiler, hedefTarih);

            if (!sonuc.Basarili)
                return BadRequest(sonuc);

            return Ok(sonuc);
        }

        // 4. GET /api/hasta/dostlarim (Sadece Oturum Acmis Kullanicinin Kendi Hayvanlari - IDOR Korumali)
        [HttpGet("hasta/dostlarim")]
        [Authorize]
        public async Task<ActionResult<List<EvcilHayvanDto>>> GetDostlarim()
        {
            var userId = GetCurrentUserId();
            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Ad)
                .Select(h => new EvcilHayvanDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Tur = h.Tur,
                    Irk = h.Irk,
                    Kilo = h.Kilo
                })
                .ToListAsync();

            return Ok(hayvanlar);
        }

        // 5. GET /api/hasta/asi-takvimi?hayvanAdi=Pamuk (Sadece Kendi Hayvanlarinin Asi Takvimi)
        [HttpGet("hasta/asi-takvimi")]
        [Authorize]
        public async Task<ActionResult<List<AsiTakvimSonucu>>> GetAsiTakvimi([FromQuery] string? hayvanAdi)
        {
            if (!string.IsNullOrWhiteSpace(hayvanAdi) && hayvanAdi.Length > 50)
                return BadRequest(new { basarili = false, mesaj = "Hayvan adı filtresi en fazla 50 karakter olabilir." });

            var userId = GetCurrentUserId();
            var takvim = await _klinikServisi.GetAsiTakvimiAsync(userId, hayvanAdi, tumKayitlar: false);
            return Ok(takvim);
        }

        // 6. GET /api/randevularim (Sadece Oturum Acmis Kullanicinin Randevulari)
        [HttpGet("randevularim")]
        [Authorize]
        public async Task<ActionResult<List<RandevuDto>>> GetRandevularim()
        {
            var userId = GetCurrentUserId();
            var randevular = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId)
                .OrderByDescending(r => r.BaslangicZamani)
                .Select(r => new RandevuDto
                {
                    Id = r.Id,
                    EvcilHayvanAdi = r.EvcilHayvan != null ? r.EvcilHayvan.Ad : "-",
                    HizmetAdi = r.Hizmet != null ? r.Hizmet.Ad : "-",
                    VeterinerAdi = r.Veteriner != null && r.Veteriner.User != null ? "Dr. " + r.Veteriner.User.AdSoyad : "-",
                    BaslangicZamani = r.BaslangicZamani,
                    BitisZamani = r.BitisZamani,
                    Ucret = r.Ucret,
                    Durum = r.Durum.ToString()
                })
                .ToListAsync();

            return Ok(randevular);
        }

        // 7. POST /api/randevular (Sahiplik, Calisma Saati ve Cakisma Korumali Randevu Olusturma)
        [HttpPost("randevular")]
        [Authorize]
        public async Task<IActionResult> RandevuOlustur([FromBody] ApiRandevuOlusturDto dto)
        {
            var userId = GetCurrentUserId();
            var sonuc = await _klinikServisi.RandevuOlusturAsync(
                userId,
                dto.EvcilHayvanId,
                dto.VeterinerId,
                dto.HizmetId,
                dto.BaslangicZamani);

            if (!sonuc.Basarili)
            {
                return BadRequest(new
                {
                    basarili = false,
                    mesaj = sonuc.Mesaj
                });
            }

            return Ok(new
            {
                basarili = true,
                mesaj = sonuc.Mesaj,
                randevuId = sonuc.Randevu?.Id,
                baslangicZamani = sonuc.Randevu?.BaslangicZamani,
                bitisZamani = sonuc.Randevu?.BitisZamani
            });
        }
    }
}