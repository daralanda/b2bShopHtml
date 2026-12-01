using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using B2bShop.Plugin;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace B2bShop.Infrastructure.Service.BildirimService
{
    public interface IBildirimService
    {
        /// <summary>Yeni iletişim mesajını yöneticilere mailler (arka planda; formu bekletmez)</summary>
        void YeniMesaj(ContactMessage m, string? urunAdi);
        /// <summary>Yeni bayilik başvurusunu yöneticilere mailler</summary>
        void YeniBasvuru(DealerApplication b);
        /// <summary>Ayarları denemek için test maili (beklenir, sonucu döner)</summary>
        Task<(bool State, string Message)> TestAsync(string? alici);
    }

    /// <summary>
    /// Yönetici bildirimleri (b2b'deki YoneticiBildirimi gibi). Alıcılar: ilgili ekranı (Mesajlar / Bayilik Başvuruları)
    /// görme yetkisi olan gruplardaki aktif kullanıcılar + Mail Ayarları'ndaki ek adresler. SMTP bilgisi MailSettings tablosunda.
    /// </summary>
    public class BildirimService(ShopDbContext db, Microsoft.Extensions.Configuration.IConfiguration config, MailParola parola) : IBildirimService
    {
        public const string MesajlarSayfasi = "/yonetim/mesaj";
        public const string BasvurularSayfasi = "/yonetim/basvuru";

        private MailSetting? Ayar() => db.MailSettings.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.MailSettingId).FirstOrDefault();

        private List<string> Alicilar(string sayfa, MailSetting ayar)
        {
            var roller = (from rp in db.RolePermissions.AsNoTracking()
                          join so in db.SecurityObjects.AsNoTracking() on rp.SecurityObjectId equals so.SecurityObjectId
                          join r in db.Roles.AsNoTracking() on rp.RoleId equals r.RoleId
                          where so.SeoUrl == sayfa && rp.Selected && r.IsActive
                          select rp.RoleId).Distinct().ToList();
            var adresler = db.Users.AsNoTracking()
                .Where(u => u.IsActive && u.RoleId != null && roller.Contains(u.RoleId.Value))
                .Select(u => u.Email).ToList();
            adresler.AddRange((ayar.NotifyEmails ?? "").Split([',', ';', ' ', '\n'], StringSplitOptions.RemoveEmptyEntries));
            return adresler.Select(a => a.Trim()).Where(a => a.Contains('@')).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string H(string? s) => WebUtility.HtmlEncode(s ?? "");

        private static string Sablon(string baslik, IEnumerable<(string Ad, string? Deger)> satirlar, string? uzunMetin, string panelYolu, string? siteAdresi) =>
            $@"<div style=""font-family:Arial,sans-serif;font-size:14px;color:#2a3042;max-width:640px"">
<div style=""background:#2a3042;color:#fbd754;padding:14px 18px;font-weight:bold;font-size:16px"">{H(baslik)}</div>
<table style=""border-collapse:collapse;width:100%;margin:12px 0"">{string.Concat(satirlar.Where(s => !string.IsNullOrWhiteSpace(s.Deger)).Select(s =>
                $@"<tr><td style=""padding:6px 10px;border-bottom:1px solid #eee;color:#74788d;width:150px"">{H(s.Ad)}</td><td style=""padding:6px 10px;border-bottom:1px solid #eee"">{H(s.Deger)}</td></tr>"))}</table>
{(uzunMetin == null ? "" : $@"<div style=""white-space:pre-wrap;background:#f8f9fa;padding:12px;border-radius:6px"">{H(uzunMetin)}</div>")}
{(string.IsNullOrEmpty(siteAdresi) ? "" : $@"<p style=""margin-top:16px""><a href=""{H(siteAdresi.TrimEnd('/') + panelYolu)}"" style=""background:#fbd754;color:#000;padding:8px 14px;text-decoration:none;border-radius:4px;font-weight:bold"">Yönetim panelinde aç</a></p>")}
<p style=""color:#999;font-size:12px"">Bu mail vitrin sitesinden otomatik gönderildi.</p></div>";

        /// <summary>Gönderimi arka plana bırakır; ayar/alıcılar istek sırasında okunur (DbContext isteğe bağlı)</summary>
        private void ArkaPlanda(string sayfa, string konu, Func<string?, string> govde)
        {
            try
            {
                var ayar = Ayar();
                if (ayar == null) return;   // mail ayarı yoksa sessizce geç
                var alicilar = Alicilar(sayfa, ayar);
                if (alicilar.Count == 0) return;
                var html = govde(null);
                _ = Task.Run(() => MailGonderici.GonderAsync(ayar.Host, ayar.Port, ayar.EnableSsl, ayar.Email, parola.Coz(ayar.Password),
                    ayar.SenderName ?? "", alicilar, konu, html));
            }
            catch (Exception ex) { HataKaydi.Yaz(ex, "Bildirim hazırlanamadı: " + konu); }
        }

        /// <summary>Maildeki "panelde aç" bağlantısı için sitenin adresi (appsettings: Site:Adres)</summary>
        private string? SiteAdresi => config["Site:Adres"];

        public void YeniMesaj(ContactMessage m, string? urunAdi) =>
            ArkaPlanda(MesajlarSayfasi, $"Yeni iletişim mesajı: {m.FullName}" + (urunAdi != null ? $" ({urunAdi})" : ""),
                _ => Sablon("Yeni iletişim mesajı", [("Ad Soyad", m.FullName), ("Firma", m.Company), ("E-posta", m.Email), ("Telefon", m.Phone),
                    ("Ürün", urunAdi), ("Tarih", m.CreatedDate.ToString("dd.MM.yyyy HH:mm")), ("IP", m.IpAddress)], m.Message, MesajlarSayfasi, SiteAdresi));

        public void YeniBasvuru(DealerApplication b) =>
            ArkaPlanda(BasvurularSayfasi, $"Yeni bayilik başvurusu: {b.CompanyName}",
                _ => Sablon("Yeni bayilik başvurusu", [("Firma", b.CompanyName), ("Yetkili", b.ContactName), ("E-posta", b.Email), ("Telefon", b.Phone),
                    ("Vergi Dairesi / No", $"{b.TaxOffice} {b.TaxNumber}".Trim()), ("İl / İlçe", $"{b.City} {b.District}".Trim()),
                    ("Adres", b.Address), ("Tarih", b.CreatedDate.ToString("dd.MM.yyyy HH:mm"))], null, BasvurularSayfasi, SiteAdresi));

        public async Task<(bool State, string Message)> TestAsync(string? alici)
        {
            var ayar = Ayar();
            if (ayar == null) return (false, "Önce mail ayarlarını kaydedin (aktif olmalı).");
            var liste = string.IsNullOrWhiteSpace(alici) ? Alicilar(MesajlarSayfasi, ayar) : [alici.Trim()];
            if (liste.Count == 0) return (false, "Alıcı yok: test adresi girin ya da Mesajlar ekranını gören bir kullanıcı ekleyin.");
            var ok = await MailGonderici.GonderAsync(ayar.Host, ayar.Port, ayar.EnableSsl, ayar.Email, parola.Coz(ayar.Password), ayar.SenderName ?? "",
                liste, "Test maili — Vitrin Yönetimi", Sablon("Test maili", [("Sunucu", $"{ayar.Host}:{ayar.Port}"), ("Gönderen", ayar.Email)], "Mail ayarları çalışıyor.", "/yonetim", SiteAdresi));
            return ok ? (true, "Test maili gönderildi: " + string.Join(", ", liste)) : (false, "Gönderilemedi. Sunucu, port, SSL, kullanıcı ve parolayı kontrol edin (ayrıntı: App_Data/Logs).");
        }
    }
}
