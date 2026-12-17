using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinigi.ViewModels
{
    public class EvcilHayvanFormViewModel : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        [Display(Name = "Dostumuzun Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür seçimi zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
        [Display(Name = "Irk")]
        public string Irk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

        [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double Kilo { get; set; }

        [Display(Name = "Fotoğraf (İsteğe Bağlı • JPG, PNG, WEBP • Maks. 5 MB)")]
        public IFormFile? FotografDosyasi { get; set; }

        public string? MevcutFotografYolu { get; set; }

        [Display(Name = "Mevcut fotoğrafı kaldır")]
        public bool FotografiKaldir { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DogumTarihi.Date > DateTime.Today)
            {
                yield return new ValidationResult(
                    "Doğum tarihi bugünden ileri bir tarih olamaz.",
                    new[] { nameof(DogumTarihi) });
            }
            else if (DogumTarihi.Date < DateTime.Today.AddYears(-40))
            {
                yield return new ValidationResult(
                    "Lütfen geçerli bir doğum tarihi giriniz.",
                    new[] { nameof(DogumTarihi) });
            }
        }
    }
}
