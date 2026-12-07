using B2bShop.Dal.Entity;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers.Yonetim
{
    // Genel CRUD ekranları: her biri yalnızca alanlarını tanımlar.

    [Route("yonetim/slider")]
    public class SliderYonetimController : CrudController<Slider>
    {
        protected override string Baslik => "Slider";
        protected override string Rota => "/yonetim/slider";
        protected override string[] ListeKolonlari => ["ImageUrl", "Title", "SortOrder", "IsActive"];
        protected override IEnumerable<Slider> Sirala(IEnumerable<Slider> l) => l.OrderBy(x => x.SortOrder);
        protected override Alan[] Alanlar =>
        [
            new("ImageUrl", "Görsel (masaüstü)", "resim", true, "Önerilen 1920×500"),
            new("MobileImageUrl", "Görsel (mobil)", "resim", Ipucu: "Önerilen 800×600, boşsa masaüstü görseli"),
            new("Title", "Başlık / alt metin", Ipucu: "Görselin açıklaması (SEO ve erişilebilirlik)"),
            new("LinkUrl", "Bağlantı", Ipucu: "/kategori/hirdavat gibi"),
            new("SortOrder", "Sıra", "sayi", Genislik: 3),
            new("IsActive", "Aktif", "bool", Genislik: 3),
        ];
    }

    [Route("yonetim/banner")]
    public class BannerYonetimController : CrudController<Banner>
    {
        protected override string Baslik => "Banner";
        protected override string Rota => "/yonetim/banner";
        protected override string[] ListeKolonlari => ["ImageUrl", "Title", "Position", "SortOrder", "IsActive"];
        protected override IEnumerable<Banner> Sirala(IEnumerable<Banner> l) => l.OrderBy(x => x.Position).ThenBy(x => x.SortOrder);
        protected override Alan[] Alanlar =>
        [
            new("ImageUrl", "Görsel", "resim", true),
            new("Title", "Başlık / alt metin"),
            new("LinkUrl", "Bağlantı"),
            new("Position", "Konum", "secim", Secenekler: [("1", "Üst (slider altı)"), ("2", "Alt (yeni ürünler altı)")], Genislik: 4),
            new("SortOrder", "Sıra", "sayi", Genislik: 4),
            new("IsActive", "Aktif", "bool", Genislik: 4),
        ];
    }

    [Route("yonetim/sayfa")]
    public class SayfaYonetimController : CrudController<ContentPage>
    {
        protected override string Baslik => "Sayfalar";
        protected override string Rota => "/yonetim/sayfa";
        protected override string[] ListeKolonlari => ["Title", "Slug", "FooterGroup", "SortOrder", "IsActive"];
        protected override IEnumerable<ContentPage> Sirala(IEnumerable<ContentPage> l) => l.OrderBy(x => x.FooterGroup).ThenBy(x => x.SortOrder);
        protected override string? OnizleUrl(ContentPage k) => "/" + k.Slug;
        protected override void KaydetmedenOnce(ContentPage k) { if (string.IsNullOrWhiteSpace(k.Slug)) k.Slug = k.Title; }
        protected override Alan[] Alanlar =>
        [
            new("Title", "Başlık", Zorunlu: true),
            new("FooterGroup", "Footer grubu", "secim", Secenekler: [("", "— Yok —"), ("1", "Kurumsal (menüde de)"), ("2", "Sözleşmeler"), ("3", "Müşteri Hizmetleri")], Genislik: 3),
            new("SortOrder", "Sıra", "sayi", Genislik: 3),
            new("Content", "İçerik", "html", true, Genislik: 12),
            new("IsActive", "Aktif", "bool"),
            .. Alan.SeoAlanlari()
        ];
    }

    [Route("yonetim/katalog")]
    public class KatalogYonetimController(IWebHostEnvironment env) : CrudController<Catalog>
    {
        protected override string Baslik => "Dijital Kataloglar";
        protected override string Rota => "/yonetim/katalog";
        protected override string[] ListeKolonlari => ["Title", "Slug", "PageCount", "SortOrder", "IsActive"];
        protected override IEnumerable<Catalog> Sirala(IEnumerable<Catalog> l) => l.OrderBy(x => x.SortOrder);
        protected override string? OnizleUrl(Catalog k) => "/katalog/" + k.Slug;
        protected override Catalog YeniKayit() => new() { PageRatio = 1.4142m, IsActive = true };
        protected override void KaydetmedenOnce(Catalog k) { if (string.IsNullOrWhiteSpace(k.Slug)) k.Slug = k.Title; }
        protected override Alan[] Alanlar =>
        [
            new("PdfKaynak", "PDF'ten dijital katalog oluştur", "pdfkatalog", Ipucu: "PDF seçin: sayfalar tarayıcıda resme çevrilip yüklenir, aşağıdaki alanlar otomatik dolar. Sonra Kaydet'e basın.", Genislik: 12),
            new("Title", "Katalog adı", Zorunlu: true),
            new("PageFolder", "Sayfa resimleri klasörü", Zorunlu: true, Ipucu: "/assets/kataloglar/kare-2026 — içinde sayfa-001.jpg, sayfa-002.jpg ..."),
            new("PageCount", "Sayfa sayısı", "sayi", true, Genislik: 3),
            new("PageRatio", "Sayfa oranı (yükseklik/genişlik)", "ondalik", true, "A4 dikey: 1,4142", Genislik: 3),
            new("PdfUrl", "PDF indirme adresi", Ipucu: "Boşsa indirme düğmesi gösterilmez"),
            new("CoverUrl", "Kapak görseli", "resim", Ipucu: "Boşsa ilk sayfa"),
            new("SortOrder", "Sıra", "sayi", Genislik: 3),
            new("IsActive", "Aktif", "bool", Genislik: 3),
            .. Alan.SeoAlanlari()
        ];

        // ---------- PDF → dijital katalog (sayfa resimleri tarayıcıda PDF.js ile üretilir, buraya yüklenir) ----------
        private string KatalogKok => Path.Combine(env.WebRootPath, "uploads", "kataloglar");

        /// <summary>Yeni katalog klasörü açar ve PDF'i (indirme için) kaydeder. Dönen klasöre sayfalar tek tek yüklenir.</summary>
        [HttpPost("pdf"), ValidateAntiForgeryToken, RequestSizeLimit(300_000_000), RequestFormLimits(MultipartBodyLengthLimit = 300_000_000)]
        public async Task<IActionResult> PdfYukle(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0) return BadRequest(new { message = "PDF seçilmedi." });
            var bas = new byte[5];
            using (var s = dosya.OpenReadStream()) { _ = await s.ReadAsync(bas); }
            if (System.Text.Encoding.ASCII.GetString(bas) != "%PDF-") return BadRequest(new { message = "Dosya geçerli bir PDF değil." });
            var ad = B2bShop.Plugin.Slug.Olustur(Path.GetFileNameWithoutExtension(dosya.FileName));
            var klasorAdi = (ad.Length > 0 ? ad[..Math.Min(ad.Length, 50)] + "-" : "") + DateTime.Now.ToString("yyyyMMddHHmmss");
            var klasor = Path.Combine(KatalogKok, klasorAdi);
            Directory.CreateDirectory(klasor);
            await using (var f = System.IO.File.Create(Path.Combine(klasor, "katalog.pdf"))) await dosya.CopyToAsync(f);
            var url = "/uploads/kataloglar/" + klasorAdi;
            return Json(new { state = true, klasor = url, pdf = url + "/katalog.pdf" });
        }

        /// <summary>Bir sayfa resmi (JPEG) — klasör yalnızca /uploads/kataloglar/ altında olabilir</summary>
        [HttpPost("sayfa"), ValidateAntiForgeryToken, RequestSizeLimit(20_000_000)]
        public async Task<IActionResult> SayfaYukle(string? klasor, int no, IFormFile? dosya)
        {
            var ad = (klasor ?? "").Replace("/uploads/kataloglar/", "");
            if (no < 1 || no > 2000 || ad.Length == 0 || ad.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '-')) || dosya == null)
                return BadRequest(new { message = "Geçersiz sayfa." });
            var hedef = Path.Combine(KatalogKok, ad);
            if (!Directory.Exists(hedef)) return BadRequest(new { message = "Katalog klasörü bulunamadı." });
            var bas = new byte[3];
            using (var s = dosya.OpenReadStream()) { _ = await s.ReadAsync(bas); }
            if (bas[0] != 0xFF || bas[1] != 0xD8 || bas[2] != 0xFF) return BadRequest(new { message = "Sayfa JPEG değil." });
            await using (var f = System.IO.File.Create(Path.Combine(hedef, $"sayfa-{no:000}.jpg"))) await dosya.CopyToAsync(f);
            return Json(new { state = true });
        }
    }

    [Route("yonetim/yonlendirme")]
    public class YonlendirmeYonetimController : CrudController<UrlRedirect>
    {
        protected override string Baslik => "301 Yönlendirmeler";
        protected override string Rota => "/yonetim/yonlendirme";
        protected override string[] ListeKolonlari => ["OldUrl", "NewUrl", "StatusCode", "HitCount", "CreatedDate"];
        protected override void KaydetmedenOnce(UrlRedirect k)
        {
            k.OldUrl = "/" + (k.OldUrl ?? "").Trim().TrimStart('/');
            k.NewUrl = (k.NewUrl ?? "").Trim();
            if (k.StatusCode != 302) k.StatusCode = 301;
        }
        protected override Alan[] Alanlar =>
        [
            new("OldUrl", "Eski adres", Zorunlu: true, Ipucu: "/eski-urun-adresi (site içi yol)"),
            new("NewUrl", "Yeni adres", Zorunlu: true, Ipucu: "/yeni-adres ya da tam adres"),
            new("StatusCode", "Tür", "secim", Secenekler: [("301", "301 Kalıcı"), ("302", "302 Geçici")], Genislik: 3),
            new("HitCount", "Kullanım", "sayi", SadeceOku: true, Genislik: 3),
        ];
    }

    [Route("yonetim/mesaj")]
    public class MesajYonetimController : CrudController<ContactMessage>
    {
        protected override string Baslik => "Gelen Mesajlar";
        protected override string Rota => "/yonetim/mesaj";
        protected override bool Ekle => false;
        protected override string[] ListeKolonlari => ["CreatedDate", "FullName", "Company", "Email", "Phone", "IsRead"];
        protected override Alan[] Alanlar =>
        [
            new("FullName", "Ad Soyad", SadeceOku: true), new("Company", "Firma", SadeceOku: true),
            new("Email", "E-posta", "eposta", SadeceOku: true), new("Phone", "Telefon", SadeceOku: true),
            new("ProductId", "Ürün Id", SadeceOku: true, Genislik: 3), new("CreatedDate", "Tarih", "tarih", SadeceOku: true, Genislik: 3),
            new("IpAddress", "IP", SadeceOku: true),
            new("Message", "Mesaj", "uzun", SadeceOku: true, Genislik: 12),
            new("IsRead", "Okundu", "bool"),
        ];

        // Mesaj açılınca okundu sayılır
        public override IActionResult Duzenle(int id = 0)
        {
            var k = Servis.Getir<ContactMessage>(id);
            if (k is { IsRead: false }) { k.IsRead = true; Servis.Kaydet(k, id); }
            return base.Duzenle(id);
        }
    }

    [Route("yonetim/basvuru")]
    public class BasvuruYonetimController : CrudController<DealerApplication>
    {
        protected override string Baslik => "Bayilik Başvuruları";
        protected override string Rota => "/yonetim/basvuru";
        protected override bool Ekle => false;
        protected override string[] ListeKolonlari => ["CreatedDate", "CompanyName", "ContactName", "Phone", "City", "Status"];
        protected override Alan[] Alanlar =>
        [
            new("CompanyName", "Firma Ünvanı", SadeceOku: true), new("ContactName", "Yetkili", SadeceOku: true),
            new("TaxOffice", "Vergi Dairesi", SadeceOku: true, Genislik: 3), new("TaxNumber", "Vergi No", SadeceOku: true, Genislik: 3),
            new("Email", "E-posta", "eposta", SadeceOku: true, Genislik: 3), new("Phone", "Telefon", SadeceOku: true, Genislik: 3),
            new("City", "İl", SadeceOku: true, Genislik: 3), new("District", "İlçe", SadeceOku: true, Genislik: 3),
            new("CreatedDate", "Tarih", "tarih", SadeceOku: true),
            new("Address", "Adres", "uzun", SadeceOku: true, Genislik: 12),
            new("Status", "Durum", "secim", Secenekler: [("0", "Yeni"), ("1", "Onaylandı"), ("2", "Reddedildi")]),
        ];
    }

    [Route("yonetim/ayarlar")]
    public class AyarYonetimController : CrudController<SiteSetting>
    {
        protected override string Baslik => "Site Ayarları";
        protected override string Rota => "/yonetim/ayarlar";
        protected override bool Ekle => false;
        protected override bool SilVar => false;
        protected override string[] ListeKolonlari => ["CompanyName"];
        // Tek kayıt: liste yerine doğrudan form
        public override IActionResult Index()
        {
            var k = Servis.Liste<SiteSetting>().OrderBy(x => x.Id).FirstOrDefault();
            if (k == null) { var y = new SiteSetting { CompanyName = "Kare El Aletleri" }; Servis.Kaydet(y, 0); k = y; }
            return Redirect($"{Rota}/duzenle/{k.Id}");
        }
        protected override Alan[] Alanlar =>
        [
            new("CompanyName", "Firma adı", Zorunlu: true), new("LogoUrl", "Logo", "resim"),
            new("Phone", "Telefon"), new("Email", "E-posta", "eposta"),
            new("Address", "Adres", "uzun", Genislik: 12),
            new("MapEmbed", "Harita (Google Maps iframe kodu)", "uzun", Genislik: 12),
            new("B2bUrl", "B2B portal adresi", Ipucu: "Bayi Girişi butonu: https://b2b.kareelaletleri.com"),
            new("DefaultMetaTitle", "Anasayfa meta başlık"), new("TitleSuffix", "Başlık eki", Ipucu: "Her sayfa başlığının sonuna: \" — Kare El Aletleri\""),
            new("DefaultMetaDescription", "Anasayfa meta açıklama", "uzun", Genislik: 12),
            new("CacheMinutes", "Önbellek süresi (dakika)", "sayi", Zorunlu: true, Ipucu: "Ürün, kategori, marka, içerik, kur ve çeviriler bu süre kadar bellekte tutulur (1-1440). Değişiklikleri hemen görmek için Pano > Önbelleği Temizle."),
            new("GoogleAnalyticsId", "Google Analytics Id", Ipucu: "G-XXXXXXX"), new("GoogleVerification", "Google Search Console doğrulama kodu"),
            new("RobotsTxt", "robots.txt (boşsa otomatik)", "uzun", Genislik: 12),
            new("OrganizationJsonLd", "Ek JSON-LD (isteğe bağlı)", "uzun", Genislik: 12),
        ];
    }
}
