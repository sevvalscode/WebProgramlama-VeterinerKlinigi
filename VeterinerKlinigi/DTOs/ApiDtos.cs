using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.DTOs
{
    public class HizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class EvcilHayvanDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public double Kilo { get; set; }
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public string VeterinerAdi { get; set; } = string.Empty;
        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
    }

    public class ApiRandevuOlusturDto
    {
        [Required(ErrorMessage = "EvcilHayvanId zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan ID giriniz.")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "VeterinerId zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner ID giriniz.")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "HizmetId zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet ID giriniz.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "BaslangicZamani zorunludur.")]
        public DateTime BaslangicZamani { get; set; }
    }
}