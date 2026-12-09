using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels
{
    public class MuayeneTamamlaViewModel
    {
        public int RandevuId { get; set; }

        [Required(ErrorMessage = "Muayene bulguları ve hekim notu zorunludur.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Muayene notu 5 ile 1000 karakter arasında olmalıdır.")]
        [Display(Name = "Muayene Bulguları ve Tedavi Notu")]
        public string MuayeneNotu { get; set; } = string.Empty;

        [Display(Name = "Bu muayenede aşı uygulandı (Dijital karneye işle)")]
        public bool AsiEklendiMi { get; set; }

        [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Uygulanan Aşı Adı")]
        public string? YeniAsiAdi { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Hatırlatma Tarihi (Opsiyonel)")]
        public DateTime? SonrakiDozTarihi { get; set; }
    }
}