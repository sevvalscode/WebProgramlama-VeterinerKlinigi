using Microsoft.AspNetCore.Http;
using VeterinerKlinigi.Constants;

namespace VeterinerKlinigi.Services
{
    public class FotografServisi : IFotografServisi
    {
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private readonly IWebHostEnvironment _env;

        public FotografServisi(IWebHostEnvironment env)
        {
            _env = env;
        }

        /// <summary>
        /// Dosyayı boyut, uzantı ve magic-byte içerik imzasına göre doğrular.
        /// Geçerliyse null, geçersizse kullanıcıya gösterilecek hata mesajını döner.
        /// </summary>
        public async Task<string?> DogrulaAsync(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0)
                return null;

            if (dosya.Length > KlinikSabitleri.FotografMaksimumByte)
                return "Fotoğraf boyutu en fazla 5 MB olabilir.";

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(uzanti) || !IzinliUzantilar.Contains(uzanti))
                return "Yalnızca JPG, PNG veya WEBP formatında görsel yükleyebilirsiniz.";

            if (!await GecerliGorselImzasiMiAsync(dosya, uzanti))
                return "Dosya içeriği seçilen görsel formatıyla uyuşmuyor (geçersiz dosya imzası).";

            return null;
        }

        private static async Task<bool> GecerliGorselImzasiMiAsync(IFormFile dosya, string uzanti)
        {
            await using var stream = dosya.OpenReadStream();
            var header = new byte[12];
            var okunan = await stream.ReadAsync(header, 0, header.Length);
            if (okunan < 8) return false;

            return uzanti switch
            {
                ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                          && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
                ".webp" => okunan >= 12
                           && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                           && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
                _ => false
            };
        }

        public async Task<string> KaydetAsync(IFormFile dosya)
        {
            var klasor = Path.Combine(_env.WebRootPath, "uploads", "pets");
            Directory.CreateDirectory(klasor);

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            var guvenliDosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
            var tamYol = Path.Combine(klasor, guvenliDosyaAdi);

            await using var stream = new FileStream(tamYol, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await dosya.CopyToAsync(stream);

            return $"/uploads/pets/{guvenliDosyaAdi}";
        }

        public void Sil(string? goreliYol)
        {
            if (string.IsNullOrWhiteSpace(goreliYol)) return;

            var uploadsKok = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "pets"));
            var dosyaAdi = Path.GetFileName(goreliYol);
            var hedefTamYol = Path.GetFullPath(Path.Combine(uploadsKok, dosyaAdi));

            // Path Traversal koruması: yalnızca uploads/pets altındaki dosyalar silinebilir
            if (hedefTamYol.StartsWith(uploadsKok + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && System.IO.File.Exists(hedefTamYol))
            {
                System.IO.File.Delete(hedefTamYol);
            }
        }
    }
}
