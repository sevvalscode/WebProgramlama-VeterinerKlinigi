using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public interface IKlinikServisi
    {
        Task<Klinik> GetKlinikAsync();
        Task<List<HizmetDto>> GetHizmetlerAsync();
        Task<List<HekimDto>> GetHekimlerAsync();
        Task<List<EvcilHayvanDto>> GetKullanicininHayvanlariAsync(string userId);
        Task<List<RandevuDto>> GetKullanicininRandevulariAsync(string userId);
        Task<List<HizmetCiroRaporuDto>> GetHizmetCiroRaporuAsync();
        Task<UygunSaatSorguSonucu> GetUygunSaatlerAsync(int hizmetId, DateTime tarih);
        Task<List<AsiTakvimSonucu>> GetAsiTakvimiAsync(string userId, string? hayvanAdi = null, bool tumKayitlar = false);
        Task<RandevuIslemSonucu> RandevuOlusturAsync(string userId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangicZamani);
        Task<UzmanOneriSonucu> UzmanOnerAsync(string belirtiler, DateTime tarih);
    }
}
