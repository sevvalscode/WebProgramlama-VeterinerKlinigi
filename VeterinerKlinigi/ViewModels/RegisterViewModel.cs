using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Þifre zorunludur.")]
        [DataType(DataType.Password)]
        [MinLength(3, ErrorMessage = "Þifre en az 3 karakter olmalýdýr.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Þifre tekrarý zorunludur.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Þifreler eþleþmiyor.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
