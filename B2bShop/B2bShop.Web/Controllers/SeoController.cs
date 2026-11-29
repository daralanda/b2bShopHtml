using B2bShop.Infrastructure.Service.KatalogService;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Xml;

namespace B2bShop.Web.Controllers
{
    /// <summary>sitemap.xml ve robots.txt (arama motorları için, veritabanından otomatik)</summary>
    public class SeoController(IKatalogService katalog) : VitrinController
    {
        [HttpGet("/robots.txt")]
        [ResponseCache(Duration = 3600)]
        public IActionResult Robots()
        {
            var ozel = Icerik.Ayarlar().RobotsTxt;
            var metin = !string.IsNullOrWhiteSpace(ozel) ? ozel :
                "User-agent: *\nDisallow: /api/\nDisallow: /hata\nDisallow: /yonetim\nDisallow: /guvenlik-kodu\nDisallow: /*?*q=\nDisallow: /*?*sirala=\n";
            if (!metin.Contains("Sitemap:", StringComparison.OrdinalIgnoreCase)) metin = metin.TrimEnd() + $"\n\nSitemap: {Kok}/sitemap.xml\n";
            return Content(metin, "text/plain", Encoding.UTF8);
        }

        [HttpGet("/sitemap.xml")]
        [ResponseCache(Duration = 3600)]
        public IActionResult Sitemap()
        {
            var ms = new MemoryStream();
            using (var w = XmlWriter.Create(ms, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true }))
            {
                const string ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
                const string img = "http://www.google.com/schemas/sitemap-image/1.1";
                w.WriteStartElement("urlset", ns);
                w.WriteAttributeString("xmlns", "image", null, img);
                void Url(string yol, string oncelik, IEnumerable<string>? resimler = null, DateTime? tarih = null)
                {
                    w.WriteStartElement("url", ns);
                    w.WriteElementString("loc", ns, Mutlak(yol));
                    if (tarih != null) w.WriteElementString("lastmod", ns, tarih.Value.ToString("yyyy-MM-dd"));
                    w.WriteElementString("priority", ns, oncelik);
                    foreach (var r in (resimler ?? []).Take(5))
                    {
                        w.WriteStartElement("image", "image", img);
                        w.WriteElementString("image", "loc", img, r);
                        w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }

                Url("/", "1.0");
                Url("/urunler", "0.9");
                Url("/markalar", "0.7");
                Url("/kataloglar", "0.6");
                Url("/iletisim", "0.5");
                foreach (var k in katalog.AnaKategoriler())
                {
                    if (!k.Seo.NoIndex) Url(k.Url, "0.8");
                    foreach (var a in k.AltKategoriler) if (!a.Seo.NoIndex) Url(a.Url, "0.7");
                }
                foreach (var m in katalog.Markalar()) if (m.UrunSayisi > 0 && !m.Seo.NoIndex) Url(m.Url, "0.6");
                foreach (var u in katalog.TumUrunler()) if (!u.Seo.NoIndex) Url(u.Url, "0.6", u.Gorseller);
                foreach (var p in Icerik.Sayfalar()) if (!p.NoIndex) Url("/" + p.Slug, "0.4", null, p.UpdatedDate);
                foreach (var c in Icerik.Kataloglar()) if (!c.NoIndex) Url("/katalog/" + c.Slug, "0.5", null, c.UpdatedDate);
                w.WriteEndElement();
            }
            return File(ms.ToArray(), "application/xml; charset=utf-8");
        }
    }
}
