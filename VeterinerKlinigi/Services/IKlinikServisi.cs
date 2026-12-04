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

    public interface IKlinikServisi
    {
        Task<List<UygunSaatSonucu>> GetUygunSaatlerAsync(int hizmetId, DateTime tarih);
        Task<List<AsiTakvimSonucu>> GetAsiTakvimiAsync(string userId, string? hayvanAdi = null, bool tumKayitlar = false);
        Task<RandevuIslemSonucu> RandevuOlusturAsync(string userId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangicZamani);
    }
}