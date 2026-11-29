using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.Service.BildirimService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers.Yonetim
{
    /// <summary>
    /// SMTP ayarları (tek kayıt). Yeni iletişim mesajı ve bayilik başvurusu bu hesapla yöneticilere maillenir.
    /// Alıcılar: Mesajlar / Bayilik Başvuruları ekranını görme yetkisi olan kullanıcılar + ek adresler.
    /// </summary>
    [Route("yonetim/mail")]
    public class MailYonetimController(IBildirimService bildirim) : CrudController<MailSetting>
    {
        protected override string Baslik => "Mail Ayarları";
        protected override string Rota => "/yonetim/mail";
        protected override bool Ekle => false;
        protected override bool SilVar => false;
        protected override string[] ListeKolonlari => ["Host"];
        protected override MailSetting YeniKayit() => new() { Port = 587, EnableSsl = true, IsActive = true };
        protected override Alan[] Alanlar =>
        [
            new("Host", "SMTP sunucusu", Zorunlu: true, Ipucu: "ör. smtp.gmail.com, mail.kareelaletleri.com"),
            new("Port", "Port", "sayi", true, "587 (TLS) ya da 465 (SSL)", Genislik: 3),
            new("EnableSsl", "SSL / TLS", "bool", Genislik: 3),
            new("Email", "Gönderen e-posta (SMTP kullanıcısı)", "eposta", true),
            new("YeniParola", "Parola", "parola", Ipucu: "Boş bırakılırsa kayıtlı parola değişmez. Gmail için uygulama şifresi gerekir."),
            new("SenderName", "Gönderen adı", Ipucu: "ör. Kare El Aletleri"),
            new("NotifyEmails", "Ek bildirim adresleri", "uzun", Ipucu: "Virgülle ayırın. Mesajlar / Bayilik Başvuruları ekranını görebilen kullanıcılara zaten gider.", Genislik: 12),
            new("IsActive", "Bildirim maillerini gönder", "bool"),
        ];

        // Tek kayıt: liste yerine doğrudan form (tam sayfa) ve test bölümü
        public override IActionResult Index()
        {
            var k = Servis.Liste<MailSetting>().OrderBy(x => x.MailSettingId).FirstOrDefault() ?? YeniKayit();
            var m = Model(k, k.MailSettingId);
            m.Kaydet = k.MailSettingId == 0 ? (Yetki?.Ekle ?? true) : (Yetki?.Duzenle ?? true);
            return View("~/Views/Yonetim/MailAyar.cshtml", m);
        }

        [HttpPost("duzenle/{id:int?}"), ValidateAntiForgeryToken]
        public override async Task<IActionResult> Duzenle(int id, IFormCollection _)
        {
            var mevcut = Servis.Liste<MailSetting>().OrderBy(x => x.MailSettingId).FirstOrDefault();
            if (mevcut == null && !(Yetki?.Ekle ?? true)) return Sonuc(false, "Ekleme yetkiniz yok.", Rota);
            var k = mevcut != null ? Servis.Getir<MailSetting>(mevcut.MailSettingId)! : YeniKayit();
            await Bagla(k, "Host", "Port", "Email", "SenderName", "NotifyEmails");
            k.EnableSsl = Request.Form["EnableSsl"].Contains("true");
            k.IsActive = Request.Form["IsActive"].Contains("true");
            var parola = Request.Form["YeniParola"].ToString();
            if (!string.IsNullOrEmpty(parola)) k.Password = parola;
            if (string.IsNullOrWhiteSpace(k.Host) || string.IsNullOrWhiteSpace(k.Email)) return Sonuc(false, "Sunucu ve e-posta zorunludur.", Rota);
            if (string.IsNullOrEmpty(k.Password)) return Sonuc(false, "Parola girin.", Rota);
            var r = Servis.Kaydet(k, k.MailSettingId);
            return Sonuc(r.State, r.Message, Rota);
        }

        [HttpPost("test"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Test(string? alici)
        {
            var (ok, mesaj) = await bildirim.TestAsync(alici);
            return Sonuc(ok, mesaj, Rota);
        }
    }
}
