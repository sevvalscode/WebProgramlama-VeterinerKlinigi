using Microsoft.AspNetCore.DataProtection;
using VeterinerKlinigi.Constants;

namespace VeterinerKlinigi.Services
{
    public interface IMcpTokenService
    {
        string TokenOlustur(string userId, TimeSpan? gecerlilikSuresi = null);
        string? TokenDogrulaVeUserIdGetir(string? token);
    }

    public class McpTokenService : IMcpTokenService
    {
        private readonly ITimeLimitedDataProtector _protector;

        public McpTokenService(IDataProtectionProvider dataProtectionProvider)
        {
            // Amaç izolasyonu (Purpose String): Bu koruyucu yalnızca MCP token üretimi ve doğrulaması için geçerlidir
            _protector = dataProtectionProvider
                .CreateProtector(KlinikSabitleri.McpTokenPurpose)
                .ToTimeLimitedDataProtector();
        }

        public string TokenOlustur(string userId, TimeSpan? gecerlilikSuresi = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException("Kullanıcı kimliği boş olamaz.", nameof(userId));

            // Varsayılan olarak 24 saat geçerli, AES-256 + HMAC-SHA256 ile imzalanmış token üretir
            var sure = gecerlilikSuresi ?? TimeSpan.FromHours(KlinikSabitleri.McpTokenGecerlilikSaat);
            return _protector.Protect(userId, sure);
        }

        public string? TokenDogrulaVeUserIdGetir(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            // Authorization: Bearer <token> formatında gelirse ön eki temizle
            var temizToken = token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? token["Bearer ".Length..].Trim()
                : token.Trim();

            try
            {
                // Süresi dolmuşsa veya tek bir karakteri bile değiştirilmişse CryptographicException fırlatır
                var userId = _protector.Unprotect(temizToken);
                return string.IsNullOrWhiteSpace(userId) ? null : userId;
            }
            catch
            {
                // Fail-Closed ilkesi: Geçersiz veya süresi dolmuş tokenlarda hata detayı sızdırmadan null döner
                return null;
            }
        }
    }
}
