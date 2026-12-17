using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels
{
    public class RandevuOlusturViewModel
    {
        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçiniz.")]
        [Display(Name = "Alınacak Hizmet")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Randevu Tarihi")]
        public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Lütfen müsait bir saat dilimi seçiniz.")]
        [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Geçerli bir saat formatı seçiniz (SS:dd).")]
        [Display(Name = "Müsait Saat")]
        public string SecilenSaat { get; set; } = string.Empty;

        // Admin: tek adımda yeni hasta (ve mevcut/yeni sahip) kaydı alanları
        public bool YeniHastaKaydi { get; set; }
        public string? SahipId { get; set; }
        public bool YeniSahipOlustur { get; set; }
        public string? YeniSahipAdSoyad { get; set; }
        public string? YeniSahipEmail { get; set; }
        public string? YeniHayvanAd { get; set; }
        public string? YeniHayvanTur { get; set; }
        public string? YeniHayvanIrk { get; set; }
    }
}