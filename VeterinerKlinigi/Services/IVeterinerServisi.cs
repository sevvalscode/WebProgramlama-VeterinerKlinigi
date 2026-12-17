using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Services
{
    public interface IVeterinerServisi
    {
        Task<List<Veteriner>> GetVeterinerlerAsync();
        Task<List<Hizmet>> GetHizmetSecenekleriAsync();
        Task<VeterinerFormViewModel?> GetFormAsync(int id);
        Task<IslemSonucu> OlusturAsync(VeterinerFormViewModel model);
        Task<IslemSonucu> GuncelleAsync(int id, VeterinerFormViewModel model);
        Task<IslemSonucu> SilAsync(int id);
        Task<Veteriner?> GetByUserIdAsync(string userId);
    }
}
