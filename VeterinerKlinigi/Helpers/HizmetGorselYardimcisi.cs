using System.Globalization;

namespace VeterinerKlinigi.Helpers
{
    /// <summary>
    /// Ana sayfadaki hizmet kartlarının görsel dosya adını belirler.
    /// Not: "dis"/"agiz" kontrolü "asi" kontrolünden önce gelmelidir
    /// ("Diş Taşı Temizliği" ifadesinde "tasi" geçtiği için aşı ile karışmamalıdır).
    /// </summary>
    public static class HizmetGorselYardimcisi
    {
        private static readonly string[] YedekGorseller =
        {
            "service-examination.png",
            "service-vaccination.png",
            "service-surgery.png",
            "service-dental.png",
            "service-grooming.png",
            "service-exotic.png"
        };

        private static readonly CultureInfo TrCulture = new("tr-TR");

        public static string GorselDosyaAdi(string? hizmetAdi, int sira)
        {
            string gorselDosya = YedekGorseller[sira % YedekGorseller.Length];
            string adNorm = Normalize(hizmetAdi);

            if (adNorm.Contains("dis") || adNorm.Contains("agiz"))
                gorselDosya = "service-dental.png";
            else if (adNorm.Contains("asi"))
                gorselDosya = "service-vaccination.png";
            else if (adNorm.Contains("cerrahi") || adNorm.Contains("ortopedi"))
                gorselDosya = "service-surgery.png";
            else if (adNorm.Contains("dermatoloji") || adNorm.Contains("tiras") || adNorm.Contains("tuy"))
                gorselDosya = "service-grooming.png";
            else if (adNorm.Contains("ic hastalik") || adNorm.Contains("egzotik"))
                gorselDosya = "service-exotic.png";
            else if (adNorm.Contains("genel") || adNorm.Contains("muayene"))
                gorselDosya = "service-examination.png";

            return gorselDosya;
        }

        private static string Normalize(string? ad)
        {
            return (ad ?? "")
                .ToLower(TrCulture)
                .Replace('ı', 'i')
                .Replace('ş', 's')
                .Replace('ğ', 'g')
                .Replace('ü', 'u')
                .Replace('ö', 'o')
                .Replace('ç', 'c');
        }
    }
}
