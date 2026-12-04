using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels
{
    public class VeterinerFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hekim ad soyadı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        [Display(Name = "E-posta (Giriş Adresi)")]
        public string Email { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [MinLength(3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [Display(Name = "Giriş Şifresi")]
        public string? Sifre { get; set; }

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Müsaitlik Başlangıç")]
        public TimeSpan MusaitlikBaslangic { get; set; } = new TimeSpan(9, 0, 0);

        [Required]
        [Display(Name = "Müsaitlik Bitiş")]
        public TimeSpan MusaitlikBitis { get; set; } = new TimeSpan(17, 0, 0);

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SecilenHizmetIdler { get; set; } = new();
    }
}