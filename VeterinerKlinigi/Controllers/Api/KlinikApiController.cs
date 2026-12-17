using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api")]
    [Produces("application/json")]
    public class KlinikApiController : ControllerBase
    {
        private readonly IKlinikServisi _klinikServisi;

        public KlinikApiController(IKlinikServisi klinikServisi)
        {
            _klinikServisi = klinikServisi;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        // 1. GET /api/klinik/hizmetler (Herkese Acik - Veri Minimizasyonu ile Hizmet Listesi)
        [HttpGet("klinik/hizmetler")]
        [AllowAnonymous]
        public async Task<ActionResult<List<HizmetDto>>> GetHizmetler()
        {
            var hizmetler = await _klinikServisi.GetHizmetlerAsync();
            return Ok(hizmetler);
        }

        // 2. GET /api/klinik/hekimler (Tüm Veteriner Hekimler - Uzmanlık, Hizmet ve Müsaitlik Bilgileri)
        [HttpGet("klinik/hekimler")]
        [AllowAnonymous]
        public async Task<ActionResult<List<HekimDto>>> GetHekimler()
        {
            var hekimler = await _klinikServisi.GetHekimlerAsync();
            return Ok(hekimler);
        }

        // 3. GET /api/klinik/musait-saatler?hizmetId=1&tarih=2026-12-14
        [HttpGet("klinik/musait-saatler")]
        [AllowAnonymous]
        public async Task<IActionResult> GetMusaitSaatler([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
        {
            var hedefTarih = (tarih ?? DateTime.Today.AddDays(1)).Date;
            var sonuc = await _klinikServisi.GetUygunSaatlerAsync(hizmetId, hedefTarih);

            switch (sonuc.HataTuru)
            {
                case SaatSorguHataTuru.GecersizHizmet:
                    return BadRequest(new { basarili = false, mesaj = "Geçerli bir hizmetId parametresi giriniz." });
                case SaatSorguHataTuru.GecmisTarih:
                    return BadRequest(new { basarili = false, mesaj = "Geçmiş bir tarih sorgulanamaz." });
                case SaatSorguHataTuru.HaftaSonu:
                    return Ok(new { basarili = false, mesaj = sonuc.Mesaj, hekimler = Array.Empty<object>() });
            }

            if (sonuc.HizmetBulunamadi)
                return NotFound(new { basarili = false, mesaj = "Belirtilen hizmet bulunamadı." });

            return Ok(new
            {
                basarili = true,
                tarih = sonuc.Tarih.ToString("yyyy-MM-dd"),
                hekimler = sonuc.Hekimler
            });
        }

        // 4. GET /api/klinik/uzman-oner?belirtiler=kusma+ve+halsizlik&tarih=2026-12-14
        [HttpGet("klinik/uzman-oner")]
        [AllowAnonymous]
        public async Task<ActionResult<UzmanOneriSonucu>> UzmanOner([FromQuery] string belirtiler, [FromQuery] DateTime? tarih)
        {
            if (string.IsNullOrWhiteSpace(belirtiler) || belirtiler.Length > KlinikSabitleri.BelirtiMaxKarakter)
                return BadRequest(new { basarili = false, mesaj = $"Belirtiler alanı 1 ile {KlinikSabitleri.BelirtiMaxKarakter} karakter arasında olmalıdır." });

            var hedefTarih = (tarih ?? DateTime.Today.AddDays(1)).Date;
            var sonuc = await _klinikServisi.UzmanOnerAsync(belirtiler, hedefTarih);

            if (!sonuc.Basarili)
                return BadRequest(sonuc);

            return Ok(sonuc);
        }

        // 5. GET /api/hasta/dostlarim (Sadece Oturum Acmis Kullanicinin Kendi Hayvanlari - IDOR Korumali)
        [HttpGet("hasta/dostlarim")]
        [Authorize]
        public async Task<ActionResult<List<EvcilHayvanDto>>> GetDostlarim()
        {
            var hayvanlar = await _klinikServisi.GetKullanicininHayvanlariAsync(GetCurrentUserId());
            return Ok(hayvanlar);
        }

        // 6. GET /api/hasta/asi-takvimi?hayvanAdi=Pamuk (Sadece Kendi Hayvanlarinin Asi Takvimi)
        [HttpGet("hasta/asi-takvimi")]
        [Authorize]
        public async Task<ActionResult<List<AsiTakvimSonucu>>> GetAsiTakvimi([FromQuery] string? hayvanAdi)
        {
            if (!string.IsNullOrWhiteSpace(hayvanAdi) && hayvanAdi.Length > KlinikSabitleri.HayvanAdiMaxKarakter)
                return BadRequest(new { basarili = false, mesaj = $"Hayvan adı filtresi en fazla {KlinikSabitleri.HayvanAdiMaxKarakter} karakter olabilir." });

            var userId = GetCurrentUserId();
            var takvim = await _klinikServisi.GetAsiTakvimiAsync(userId, hayvanAdi, tumKayitlar: false);
            return Ok(takvim);
        }

        // 7. GET /api/randevularim (Sadece Oturum Acmis Kullanicinin Randevulari)
        [HttpGet("randevularim")]
        [Authorize]
        public async Task<ActionResult<List<RandevuDto>>> GetRandevularim()
        {
            var randevular = await _klinikServisi.GetKullanicininRandevulariAsync(GetCurrentUserId());
            return Ok(randevular);
        }

        // 8. POST /api/randevular (Sahiplik, Calisma Saati ve Cakisma Korumali Randevu Olusturma)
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

            return StatusCode(StatusCodes.Status201Created, new
            {
                basarili = true,
                mesaj = sonuc.Mesaj,
                randevuId = sonuc.Randevu?.Id,
                baslangicZamani = sonuc.Randevu?.BaslangicZamani,
                bitisZamani = sonuc.Randevu?.BitisZamani
            });
        }

        // 9. GET /api/raporlar/hizmet-ciro (Sadece Admin - Hizmet Turune Gore Randevu Sayisi ve Toplam Ciro)
        [HttpGet("raporlar/hizmet-ciro")]
        [Authorize(Roles = KlinikSabitleri.RolAdmin)]
        public async Task<ActionResult<List<HizmetCiroRaporuDto>>> GetHizmetCiroRaporu()
        {
            var rapor = await _klinikServisi.GetHizmetCiroRaporuAsync();
            return Ok(rapor);
        }
    }
}
