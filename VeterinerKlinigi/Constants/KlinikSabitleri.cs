namespace VeterinerKlinigi.Constants
{
    /// <summary>
    /// Uygulama genelinde kullanılan rol adları, süre ve limit değerleri tek yerde tutulur.
    /// </summary>
    public static class KlinikSabitleri
    {
        // Roller
        public const string RolAdmin = "Admin";
        public const string RolVeteriner = "Veteriner";
        public const string RolUye = "Uye";

        public static readonly string[] Roller = { RolAdmin, RolVeteriner, RolUye };

        // [Authorize(Roles = ...)] öznitelikleri için birleşik sabitler
        public const string RollerUyeAdmin = RolUye + "," + RolAdmin;
        public const string RollerVeterinerAdmin = RolVeteriner + "," + RolAdmin;

        // Randevu planlama
        public const int VarsayilanSlotAdimiDakika = 30;

        // Aşı takvimi
        public const int YaklasanAsiGun = 30;

        // Klinik varsayılanları (veritabanında kayıt yoksa kullanılır)
        public const string VarsayilanKlinikAd = "PatiVet Veteriner Kliniği";
        public const string VarsayilanKlinikAdres = "Serdivan / Sakarya";
        public const string VarsayilanKlinikTelefon = "0264 000 00 00";
        public static readonly TimeSpan VarsayilanAcilisSaati = new(9, 0, 0);
        public static readonly TimeSpan VarsayilanKapanisSaati = new(18, 0, 0);

        // Doğrulama limitleri
        public const int BelirtiMaxKarakter = 300;
        public const int HayvanAdiMaxKarakter = 50;
        public const int FotografMaksimumByte = 5 * 1024 * 1024;

        // MCP
        public const int McpTokenGecerlilikSaat = 24;
        public const string McpTokenPurpose = "PatiVet.Mcp.AuthToken.v1";
    }
}
