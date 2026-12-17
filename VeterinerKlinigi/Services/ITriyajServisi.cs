namespace VeterinerKlinigi.Services
{
    public class TriyajSonucu
    {
        public string Kategori { get; set; } = string.Empty;
        public string UzmanlikAnahtari { get; set; } = string.Empty;
    }

    public interface ITriyajServisi
    {
        TriyajSonucu Degerlendir(string belirtiler);
    }
}
