using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Services
{
    public interface IRandevuServisi
    {
        Task<List<Randevu>> GetGorunumAsync(string userId, bool isAdmin, RandevuDurumu? durum);
        Task<IslemSonucu> OlusturAsync(RandevuOlusturViewModel model, string currentUserId, bool isAdmin);
        Task<IslemSonucu> IptalEtAsync(int randevuId, string userId, bool isAdmin);
        Task<HekimPaneliVerisi> GetHekimPaneliAsync(int? veterinerId, bool isAdmin, RandevuDurumu? durum, DateTime? tarih);
        Task<IslemSonucu> OnaylaAsync(int randevuId, int? aktifVeterinerId, bool isAdmin);
        Task<IslemSonucu> ReddetAsync(int randevuId, int? aktifVeterinerId, bool isAdmin);
        Task<MuayeneFormSonucu> MuayeneFormuGetirAsync(int randevuId, int? aktifVeterinerId, bool isAdmin);
        Task<MuayeneTamamlaSonucu> MuayeneTamamlaAsync(int randevuId, MuayeneTamamlaViewModel model, int? aktifVeterinerId, bool isAdmin, bool modelStateGecerli);
    }
}
