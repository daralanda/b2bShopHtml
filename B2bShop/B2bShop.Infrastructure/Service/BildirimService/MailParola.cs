using Microsoft.AspNetCore.DataProtection;

namespace B2bShop.Infrastructure.Service.BildirimService
{
    /// <summary>
    /// SMTP parolası veritabanında düz metin durmaz: ASP.NET Data Protection ile şifrelenir ("dp:" önekiyle saklanır).
    /// Anahtarlar App_Data/Keys altında; veritabanı tek başına ele geçse de parola okunamaz.
    /// Öneki olmayan eski kayıtlar (ör. b2b'den kopyalanan) düz metin kabul edilir; panelden bir kez kaydedilince şifrelenir.
    /// </summary>
    public class MailParola(IDataProtectionProvider dp)
    {
        private const string Onek = "dp:";
        private readonly IDataProtector _koruma = dp.CreateProtector("MailSettings.Password");

        public string Sifrele(string parola) => string.IsNullOrEmpty(parola) || parola.StartsWith(Onek) ? parola : Onek + _koruma.Protect(parola);

        public string Coz(string? kayit)
        {
            if (string.IsNullOrEmpty(kayit) || !kayit.StartsWith(Onek)) return kayit ?? "";
            try { return _koruma.Unprotect(kayit[Onek.Length..]); }
            catch (System.Security.Cryptography.CryptographicException ex)
            {
                B2bShop.Plugin.HataKaydi.Yaz(ex, "Mail parolası çözülemedi (anahtarlar değişmiş olabilir); parolayı panelden yeniden girin");
                return "";
            }
        }
    }
}
