namespace B2bShop.Infrastructure.Service.OnbellekService
{
    /// <summary>
    /// Vitrin önbellek süresi (katalog, içerik, kur, dil). Yönetim > Site Ayarları > "Önbellek süresi" alanından gelir;
    /// açılışta veritabanından okunur, ayar kaydedilince güncellenir. Geçersizse appsettings Katalog:OnbellekDakika, o da yoksa 10 dk.
    /// </summary>
    public class OnbellekAyari(Microsoft.Extensions.Configuration.IConfiguration config)
    {
        private int dakika = int.TryParse(config["Katalog:OnbellekDakika"], out var d) && d > 0 ? d : 10;

        public int Dakika { get => dakika; set { if (value is > 0 and <= 1440) dakika = value; } }
        public TimeSpan Sure => TimeSpan.FromMinutes(dakika);
    }
}
