using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels
{
    public class ProfilViewModel
    {
        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Display(Name = "E-posta Adresi")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(20)]
        [Display(Name = "Telefon Numarası")]
        public string? Telefon { get; set; }

        public string RolAdi { get; set; } = string.Empty;

        // Veteriner Hekime Ozel Alanlar
        public bool VeterinerMi { get; set; }

        [StringLength(100, ErrorMessage = "Uzmanlık alanı en fazla 100 karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string? UzmanlikAlani { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Çalışma Başlangıç Saati")]
        public TimeSpan? MusaitlikBaslangic { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Çalışma Bitiş Saati")]
        public TimeSpan? MusaitlikBitis { get; set; }

        public List<string> VerdigiHizmetler { get; set; } = new();

        // Opsiyonel Sifre Degistirme
        [DataType(DataType.Password)]
        [Display(Name = "Mevcut Şifre")]
        public string? MevcutSifre { get; set; }

        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Yeni şifre en az 6 karakter olmalıdır.")]
        [Display(Name = "Yeni Şifre")]
        public string? YeniSifre { get; set; }

        [DataType(DataType.Password)]
        [Compare("YeniSifre", ErrorMessage = "Yeni şifreler birbiriyle eşleşmiyor.")]
        [Display(Name = "Yeni Şifre (Tekrar)")]
        public string? YeniSifreTekrar { get; set; }
    }
}