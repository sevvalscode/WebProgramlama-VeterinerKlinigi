namespace VeterinerKlinigi.Helpers
{
    public static class TurkceMetinYardimcisi
    {
        /// <summary>
        /// Türkçe büyük harfli özel karakterleri de doğru küçülterek karşılaştırma metni üretir.
        /// </summary>
        public static string Kucult(string metin)
        {
            return metin
                .Replace("İ", "i")
                .Replace("I", "ı")
                .Replace("Ş", "ş")
                .Replace("Ğ", "ğ")
                .Replace("Ü", "ü")
                .Replace("Ö", "ö")
                .Replace("Ç", "ç")
                .ToLowerInvariant();
        }
    }
}
