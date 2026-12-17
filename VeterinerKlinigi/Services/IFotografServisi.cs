using Microsoft.AspNetCore.Http;

namespace VeterinerKlinigi.Services
{
    public interface IFotografServisi
    {
        Task<string?> DogrulaAsync(IFormFile? dosya);
        Task<string> KaydetAsync(IFormFile dosya);
        void Sil(string? goreliYol);
    }
}
