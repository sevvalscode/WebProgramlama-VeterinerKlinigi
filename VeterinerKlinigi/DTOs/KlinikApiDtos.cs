namespace VeterinerKlinigi.DTOs
{
    public class HekimDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public TimeSpan MusaitlikBaslangic { get; set; }
        public TimeSpan MusaitlikBitis { get; set; }
        public List<HizmetDto> Hizmetler { get; set; } = new();
    }

    public class HizmetCiroRaporuDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}
