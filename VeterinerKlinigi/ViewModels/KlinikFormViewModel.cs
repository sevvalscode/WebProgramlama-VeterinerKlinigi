using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels
{
    public class KlinikFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(250)]
        public string Adres { get; set; } = string.Empty;

        [Phone]
        public string Telefon { get; set; } = string.Empty;

        [Required]
        public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

        [Required]
        public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);
    }
}
