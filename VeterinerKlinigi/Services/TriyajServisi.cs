using VeterinerKlinigi.Helpers;

namespace VeterinerKlinigi.Services
{
    /// <summary>
    /// Girilen belirtilere göre deterministik ön triyaj kuralını çalıştırır.
    /// Belirti sözlüğü ve kategori eşlemeleri yalnızca burada tanımlıdır.
    /// </summary>
    public class TriyajServisi : ITriyajServisi
    {
        private static readonly (string Kategori, string UzmanlikAnahtar, string[] BelirtiAnahtarlari)[] Kurallar =
        {
            ("Dermatolojik ve Kulak Bulguları", "dermatoloji", new[] { "kaşıntı", "tüy", "kızarıklık", "deri", "egzama", "mantar", "kulak", "pire", "kene", "kepek", "yara", "kabuk" }),
            ("Ortopedi, Travma ve Cerrahi Bulgular", "cerrahi", new[] { "topallama", "aksama", "kırık", "çarpma", "düşme", "kanama", "şişlik", "ameliyat", "kısırlaştırma", "travma", "incinme", "yutma" }),
            ("Ağız ve Diş Sağlığı Bulguları", "diş", new[] { "diş", "ağız kokusu", "diş eti", "salya", "çiğneme", "tartar" }),
            ("Göz Hastalıkları Bulguları", "göz", new[] { "göz", "çapak", "sulanma", "görme" }),
            ("Koruyucu Hekimlik ve Aşı Takibi", "aşı", new[] { "aşı", "parazit", "rutin", "kontrol", "check-up" }),
            ("Sindirim, Solunum ve İç Hastalıkları Bulguları", "iç hastalıkları", new[] { "kusma", "ishal", "iştahsızlık", "ateş", "halsizlik", "öksürük", "hapşırık", "nefes", "idrar", "kabızlık", "titreme", "mide", "karın" })
        };

        private const string VarsayilanKategori = "Genel Klinik Değerlendirme";
        private const string VarsayilanUzmanlik = "iç hastalıkları";

        public TriyajSonucu Degerlendir(string belirtiler)
        {
            string metin = TurkceMetinYardimcisi.Kucult(belirtiler);

            foreach (var kural in Kurallar)
            {
                if (kural.BelirtiAnahtarlari.Any(anahtar => metin.Contains(anahtar)))
                {
                    return new TriyajSonucu
                    {
                        Kategori = kural.Kategori,
                        UzmanlikAnahtari = kural.UzmanlikAnahtar
                    };
                }
            }

            return new TriyajSonucu
            {
                Kategori = VarsayilanKategori,
                UzmanlikAnahtari = VarsayilanUzmanlik
            };
        }
    }
}
