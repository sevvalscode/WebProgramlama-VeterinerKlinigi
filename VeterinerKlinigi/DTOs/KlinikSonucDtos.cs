namespace VeterinerKlinigi.DTOs
{
    public class UygunSaatSonucu
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<string> MusaitSaatler { get; set; } = new();
    }

    public enum SaatSorguHataTuru
    {
        Yok = 0,
        GecersizHizmet = 1,
        GecmisTarih = 2,
        HaftaSonu = 3
    }

    public class UygunSaatSorguSonucu
    {
        public bool Basarili { get; set; }
        public bool HizmetBulunamadi { get; set; }
        public SaatSorguHataTuru HataTuru { get; set; } = SaatSorguHataTuru.Yok;
        public string Mesaj { get; set; } = string.Empty;
        public DateTime Tarih { get; set; }
        public List<UygunSaatSonucu> Hekimler { get; set; } = new();
    }

    public class AsiTakvimSonucu
    {
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string TurIrk { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string Durum { get; set; } = string.Empty;
    }

    public class RandevuIslemSonucu
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public Models.Randevu? Randevu { get; set; }
    }

    public class UzmanOneriSonucu
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public string OnTaniKategorisi { get; set; } = string.Empty;
        public string OnerilenUzmanlik { get; set; } = string.Empty;
        public int OnerilenHizmetId { get; set; }
        public string OnerilenHizmetAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public DateTime Tarih { get; set; }
        public List<UygunSaatSonucu> UygunHekimler { get; set; } = new();
        public string TibbiUyari { get; set; } =
            "Bu yönlendirme girilen belirtilere dayalı ön triyaj amaçlıdır; kesin tanı klinik muayene sonucunda veteriner hekim tarafından konulur.";
    }

    public class AlanHatasi
    {
        public string Alan { get; set; } = string.Empty;
        public string Mesaj { get; set; } = string.Empty;
    }

    /// <summary>
    /// Servislerden controller'lara dönen genel işlem sonucu.
    /// </summary>
    public class IslemSonucu
    {
        public bool Basarili { get; set; }
        public bool Bulunamadi { get; set; }
        public bool Yetkisiz { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public List<AlanHatasi> AlanHatalari { get; set; } = new();

        public static IslemSonucu BasariliSonuc(string mesaj = "") => new() { Basarili = true, Mesaj = mesaj };
        public static IslemSonucu HataSonuc(string mesaj) => new()
        {
            Basarili = false,
            Mesaj = mesaj,
            AlanHatalari = new List<AlanHatasi> { new() { Alan = string.Empty, Mesaj = mesaj } }
        };
    }

    public class HekimPaneliVerisi
    {
        public List<Models.Randevu> Randevular { get; set; } = new();
        public int BugunSayisi { get; set; }
        public int BekleyenSayisi { get; set; }
        public int OnayliSayisi { get; set; }
        public int TamamlananSayisi { get; set; }
    }

    public class MuayeneFormSonucu
    {
        public bool Basarili { get; set; }
        public bool Bulunamadi { get; set; }
        public bool Yetkisiz { get; set; }
        public string HataMesaji { get; set; } = string.Empty;
        public Models.Randevu? Randevu { get; set; }
    }

    public class MuayeneTamamlaSonucu
    {
        public bool Basarili { get; set; }
        public bool Bulunamadi { get; set; }
        public bool Yetkisiz { get; set; }
        public bool FormuYenidenGoster { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public string HataMesaji { get; set; } = string.Empty;
        public List<AlanHatasi> AlanHatalari { get; set; } = new();
        public Models.Randevu? Randevu { get; set; }
    }
}
