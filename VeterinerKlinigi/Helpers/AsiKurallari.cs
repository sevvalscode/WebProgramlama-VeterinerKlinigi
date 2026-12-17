using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Helpers
{
    public enum AsiDurumu
    {
        Tamamlandi,
        Gecikmis,
        Yaklasan,
        Planli
    }

    /// <summary>
    /// Aşı durum etiketi, filtreleme ve 30 günlük yaklaşan doz eşiği tek yerde tanımlanır.
    /// </summary>
    public static class AsiKurallari
    {
        public static AsiDurumu DurumHesapla(DateTime? sonrakiDozTarihi, DateTime bugun)
        {
            if (!sonrakiDozTarihi.HasValue)
                return AsiDurumu.Tamamlandi;

            var tarih = sonrakiDozTarihi.Value.Date;
            if (tarih < bugun.Date)
                return AsiDurumu.Gecikmis;
            if (tarih <= bugun.Date.AddDays(KlinikSabitleri.YaklasanAsiGun))
                return AsiDurumu.Yaklasan;
            return AsiDurumu.Planli;
        }

        public static string DurumEtiketi(DateTime? sonrakiDozTarihi, DateTime bugun)
        {
            return DurumHesapla(sonrakiDozTarihi, bugun) switch
            {
                AsiDurumu.Gecikmis => "Gecikmiş Doz",
                AsiDurumu.Yaklasan => "Yaklaşıyor",
                AsiDurumu.Planli => "Planlandı",
                _ => "Tamamlandı"
            };
        }

        public static bool YaklasanVeyaGecikmis(DateTime? sonrakiDozTarihi, DateTime bugun)
        {
            return sonrakiDozTarihi.HasValue &&
                   sonrakiDozTarihi.Value.Date <= bugun.Date.AddDays(KlinikSabitleri.YaklasanAsiGun);
        }

        public static IQueryable<AsiKaydi> DurumFiltrele(IQueryable<AsiKaydi> sorgu, string? durum, DateTime bugun)
        {
            var yakinSinir = bugun.AddDays(KlinikSabitleri.YaklasanAsiGun);
            return durum switch
            {
                "gecikmis" => sorgu.Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date < bugun),
                "yaklasan" => sorgu.Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun && a.SonrakiDozTarihi.Value.Date <= yakinSinir),
                "planli" => sorgu.Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date > yakinSinir),
                "tamamlandi" => sorgu.Where(a => !a.SonrakiDozTarihi.HasValue),
                _ => sorgu
            };
        }
    }
}
