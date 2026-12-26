using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.Service.KatalogService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers.Yonetim
{
    /// <summary>
    /// Vitrin kategorileri (2 kırılım). b2b'den aktarılanlar ve panelden eklenenler aynı tabloda.
    /// b2b'den gelen kategori silinemez (pasif yapılır); ürünleri b2b'deki kategorisine göre buraya düşer.
    /// </summary>
    [Route("yonetim/kategori")]
    public class KategoriYonetimController(IKatalogService katalog) : CrudController<Category>
    {
        protected override string Baslik => "Kategoriler";
        protected override string Rota => "/yonetim/kategori";
        protected override string[] ListeKolonlari => ["Name", "ParentId", "Slug", "B2bCategoryId", "SortOrder", "IsActive"];
        protected override (string, string, string)[] EkIslemler => [("b2b'den kategori/marka aktar ve güncelle", "/yonetim/kategori/aktar", "bx-import")];
        protected override string? OnizleUrl(Category k) => katalog.KategoriYonetim(k.Id)?.Url;
        protected override void KaydetmedenOnce(Category k) { if (string.IsNullOrWhiteSpace(k.Slug)) k.Slug = k.Name; }

        // Ana kategoriler önce, alt kategoriler üstünün hemen altında
        protected override IEnumerable<Category> Sirala(IEnumerable<Category> l)
        {
            var liste = l.ToList();
            return liste.Where(x => x.ParentId == null).OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
                .SelectMany(a => new[] { a }.Concat(liste.Where(x => x.ParentId == a.Id).OrderBy(x => x.SortOrder).ThenBy(x => x.Name)))
                .Concat(liste.Where(x => x.ParentId != null && !liste.Any(a => a.Id == x.ParentId && a.ParentId == null)));
        }

        protected override Alan[] Alanlar =>
        [
            new("Name", "Kategori adı", Zorunlu: true),
            new("ParentId", "Üst kategori", "secim", Ipucu: "Boşsa ana kategori. En fazla 2 kırılım.",
                Secenekler: [("", "— Ana kategori —"), .. Servis.Liste<Category>().Where(x => x.ParentId == null).OrderBy(x => x.Name).Select(x => (x.Id.ToString(), x.Name))]),
            new("SortOrder", "Sıra", "sayi", Genislik: 3),
            new("IsActive", "Aktif (vitrinde göster)", "bool", Genislik: 3),
            new("ImageUrl", "Kategori görseli", "resim"),
            new("B2bCategoryId", "b2b kategori Id", "sayi", SadeceOku: true, Ipucu: "b2b'den aktarıldıysa dolu; ürünler bu eşleşmeyle gelir.", Genislik: 3),
            new("Description", "Kategori metni (liste altında, SEO)", "html", Genislik: 12),
            .. Alan.SeoAlanlari()
        ];

        [HttpPost("aktar"), ValidateAntiForgeryToken]
        public IActionResult Aktar()
        {
            var r = Servis.B2bdenAktar();
            return Sonuc(r.State, r.Message, Rota);
        }
    }

    [Route("yonetim/marka")]
    public class MarkaYonetimController(IKatalogService katalog) : CrudController<Brand>
    {
        protected override string Baslik => "Markalar";
        protected override string Rota => "/yonetim/marka";
        protected override string[] ListeKolonlari => ["LogoUrl", "Name", "Slug", "B2bBrandId", "SortOrder", "IsActive"];
        protected override (string, string, string)[] EkIslemler => [("b2b'den kategori/marka aktar ve güncelle", "/yonetim/marka/aktar", "bx-import")];
        protected override IEnumerable<Brand> Sirala(IEnumerable<Brand> l) => l.OrderBy(x => x.SortOrder).ThenBy(x => x.Name);
        protected override string? OnizleUrl(Brand k) => katalog.MarkaYonetim(k.Id)?.Url;
        protected override void KaydetmedenOnce(Brand k) { if (string.IsNullOrWhiteSpace(k.Slug)) k.Slug = k.Name; }
        protected override Alan[] Alanlar =>
        [
            new("Name", "Marka adı", Zorunlu: true, Ipucu: "b2b'deki aynı adlı markaların ürünleri bu markada listelenir."),
            new("LogoUrl", "Logo", "resim"),
            new("SortOrder", "Sıra", "sayi", Genislik: 3),
            new("IsActive", "Aktif (vitrinde göster)", "bool", Genislik: 3),
            new("B2bBrandId", "b2b marka Id", "sayi", SadeceOku: true, Genislik: 3),
            new("Description", "Marka metni (SEO)", "html", Genislik: 12),
            .. Alan.SeoAlanlari()
        ];

        [HttpPost("aktar"), ValidateAntiForgeryToken]
        public IActionResult Aktar()
        {
            var r = Servis.B2bdenAktar();
            return Sonuc(r.State, r.Message, Rota);
        }
    }

    [Route("yonetim/sosyal")]
    public class SosyalYonetimController : CrudController<SocialLink>
    {
        protected override string Baslik => "Sosyal Medya";
        protected override string Rota => "/yonetim/sosyal";
        protected override string[] ListeKolonlari => ["Platform", "Url", "SortOrder", "IsActive"];
        protected override IEnumerable<SocialLink> Sirala(IEnumerable<SocialLink> l) => l.OrderBy(x => x.SortOrder);
        protected override void KaydetmedenOnce(SocialLink k)
        {
            k.Url = (k.Url ?? "").Trim();
            if (k.Url.Length > 0 && !k.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) k.Url = "https://" + k.Url;
            if (string.IsNullOrWhiteSpace(k.Platform)) k.Platform = Ikonlar.FirstOrDefault(x => x.Deger == k.Icon).Metin ?? "Bağlantı";
        }
        private static readonly (string Deger, string Metin)[] Ikonlar =
        [
            ("bxl-instagram", "Instagram"), ("bxl-facebook-circle", "Facebook"), ("bxl-linkedin-square", "LinkedIn"),
            ("bxl-youtube", "YouTube"), ("bxl-twitter", "X (Twitter)"), ("bx-video", "TikTok"), ("bxl-whatsapp", "WhatsApp"),
            ("bxl-pinterest", "Pinterest"), ("bxl-telegram", "Telegram"), ("bx-globe", "Web sitesi"), ("bx-link", "Diğer")
        ];
        protected override Alan[] Alanlar =>
        [
            new("Icon", "Simge", "secim", Secenekler: Ikonlar, Genislik: 4),
            new("Platform", "Ad", Ipucu: "Boşsa simgenin adı", Genislik: 4),
            new("SortOrder", "Sıra", "sayi", Genislik: 2),
            new("IsActive", "Aktif", "bool", Genislik: 2),
            new("Url", "Adres", Zorunlu: true, Ipucu: "https://www.instagram.com/hesabiniz", Genislik: 12),
        ];
    }
}
