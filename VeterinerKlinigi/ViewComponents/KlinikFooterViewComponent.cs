using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.ViewComponents
{
    /// <summary>
    /// Footer'daki klinik adı, adres, telefon ve çalışma saatlerini her sayfada
    /// veritabanından getirir. _Layout artık HomeController'ın ViewBag'ine bağımlı değildir.
    /// </summary>
    public class KlinikFooterViewComponent : ViewComponent
    {
        private readonly IKlinikServisi _klinikServisi;

        public KlinikFooterViewComponent(IKlinikServisi klinikServisi)
        {
            _klinikServisi = klinikServisi;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            Klinik klinik = await _klinikServisi.GetKlinikAsync();
            return View(klinik);
        }
    }
}
