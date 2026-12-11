using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class UygunSaatSonucu
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<string> MusaitSaatler { get; set; } = new();
    }

    public class AsiTakvimSonucu
    {
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string TurIrk { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string Durum { get; set; } = string.Empty;
    }

    public class RandevuIslemSonucu
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public Randevu? Randevu { get; set; }
    }

    public class UzmanOneriSonucu
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public string OnTaniKategorisi { get; set; } = string.Empty;
        public string OnerilenUzmanlik { get; set; } = string.Empty;
        public int OnerilenHizmetId { get; set; }
        public string OnerilenHizmetAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public DateTime Tarih { get; set; }
        public List<UygunSaatSonucu> UygunHekimler { get; set; } = new();
        public string TibbiUyari { get; set; } =
            "Bu yönlendirme girilen belirtilere dayalı ön triyaj amaçlıdır; kesin tanı klinik muayene sonucunda veteriner hekim tarafından konulur.";
    }

    public interface IKlinikServisi
    {
        Task<List<UygunSaatSonucu>> GetUygunSaatlerAsync(int hizmetId, DateTime tarih);
        Task<List<AsiTakvimSonucu>> GetAsiTakvimiAsync(string userId, string? hayvanAdi = null, bool tumKayitlar = false);
        Task<RandevuIslemSonucu> RandevuOlusturAsync(string userId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangicZamani);
        Task<UzmanOneriSonucu> UzmanOnerAsync(string belirtiler, DateTime tarih);
    }
}