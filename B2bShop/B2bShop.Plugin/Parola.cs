using System.Security.Cryptography;

namespace B2bShop.Plugin
{
    /// <summary>Parola özeti: PBKDF2-SHA256, 100.000 tur, tuzlu. Biçim: "pbkdf2$tur$tuz$ozet" (base64)</summary>
    public static class Parola
    {
        private const int Tur = 100_000;

        public static string Ozetle(string parola)
        {
            var tuz = RandomNumberGenerator.GetBytes(16);
            var ozet = Rfc2898DeriveBytes.Pbkdf2(parola, tuz, Tur, HashAlgorithmName.SHA256, 32);
            return $"pbkdf2${Tur}${Convert.ToBase64String(tuz)}${Convert.ToBase64String(ozet)}";
        }

        public static bool Dogrula(string parola, string? kayit)
        {
            var p = (kayit ?? "").Split('$');
            if (p.Length != 4 || p[0] != "pbkdf2" || !int.TryParse(p[1], out var tur)) return false;
            try
            {
                var tuz = Convert.FromBase64String(p[2]);
                var beklenen = Convert.FromBase64String(p[3]);
                var ozet = Rfc2898DeriveBytes.Pbkdf2(parola, tuz, tur, HashAlgorithmName.SHA256, beklenen.Length);
                return CryptographicOperations.FixedTimeEquals(ozet, beklenen);
            }
            catch { return false; }
        }

        /// <summary>En az 8 karakter, harf ve rakam</summary>
        public static string? Kontrol(string? parola) =>
            string.IsNullOrEmpty(parola) || parola.Length < 8 || !parola.Any(char.IsLetter) || !parola.Any(char.IsDigit)
                ? "Parola en az 8 karakter olmalı, harf ve rakam içermelidir." : null;
    }
}
