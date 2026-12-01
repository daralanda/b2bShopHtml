using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.Service.FormService;
using B2bShop.Infrastructure.Service.KatalogService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace B2bShop.Web.Controllers
{
    /// <summary>Kurumsal sayfalar, dijital kataloglar, iletişim ve bayilik başvurusu</summary>
    public class IcerikController(IFormService form, IKatalogService katalog, B2bShop.Web.Services.GuvenlikKodu captcha) : VitrinController
    {
        /// <summary>Eski sayfa adresi (/sayfa/...) → yeni adres (/hakkimizda) 301. Sayfa görüntüleme: UrunController.Kok</summary>
        [HttpGet("/sayfa/{slug}")]
        public IActionResult Sayfa(string slug) => Icerik.Sayfa(slug) is { } p ? RedirectPermanent("/" + p.Slug) : Bulunamadi();

        [HttpGet("/kataloglar")]
        public IActionResult Kataloglar()
        {
            var s = Seo("Dijital Kataloglar", "Kare El Aletleri dijital ürün kataloglarını sayfa sayfa inceleyin.", "/kataloglar", "katalog");
            s.Yol.Add(("Dijital Katalog", null));
            return View(Icerik.Kataloglar());
        }

        [HttpGet("/katalog/{slug}")]
        public IActionResult Katalog(string slug)
        {
            var k = Icerik.Katalog(slug);
            if (k == null) return Bulunamadi();
            var s = Seo(k.Title, k.MetaDescription ?? $"{k.Title} — {k.PageCount} sayfalık dijital katalog.", "/katalog/" + k.Slug, "katalog");
            SeoUygula(s, new() { MetaTitle = k.MetaTitle, MetaDescription = k.MetaDescription, Canonical = k.Canonical, OgImageUrl = k.OgImageUrl, NoIndex = k.NoIndex });
            s.OgResim ??= Mutlak(k.CoverUrl ?? $"{k.PageFolder}/1.jpg");
            s.Yol.Add(("Dijital Katalog", "/kataloglar"));
            s.Yol.Add((k.Title, null));
            return View(k);
        }

        [HttpGet("/iletisim")]
        public IActionResult Iletisim(int? urun) => IletisimSayfasi(new ContactMessage { ProductId = urun });

        [HttpPost("/iletisim"), ValidateAntiForgeryToken, EnableRateLimiting("form")]
        public IActionResult Iletisim(ContactMessage m, string? web, string? kodBelirtec, string? kod)
        {
            if (!string.IsNullOrEmpty(web)) return Redirect("/iletisim");   // bal küpü alanı doluysa bot
            if (!captcha.Dogrula(kodBelirtec, kod)) return IletisimSayfasi(m, "Güvenlik kodu hatalı ya da süresi doldu. Lütfen yeni kodu girin.", false);
            m.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var r = form.MesajKaydet(m);
            return IletisimSayfasi(r.State ? new ContactMessage() : m, r.Message, r.State);
        }

        private IActionResult IletisimSayfasi(ContactMessage f, string? sonuc = null, bool basarili = false)
        {
            var a = Icerik.Ayarlar();
            var s = Seo("İletişim", $"{a.CompanyName} iletişim bilgileri: {a.Address} · {a.Phone}", "/iletisim", "iletisim");
            s.Yol.Add(("İletişim", null));
            ViewData["KodBelirtec"] = captcha.Yeni();
            return View("Iletisim", new IletisimModel
            {
                Ayar = a, Form = f, Sonuc = sonuc, Basarili = basarili,
                Urun = f.ProductId is int id ? katalog.Urun(id) : null
            });
        }

        /// <summary>Güvenlik kodu görseli (SVG). "yeni=1" ile yeni kod ve belirteç (JSON) verir.</summary>
        [HttpGet("/guvenlik-kodu"), EnableRateLimiting("api")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult GuvenlikKoduGorsel(string? t, bool yeni = false)
        {
            if (yeni) return Json(new { t = captcha.Yeni() });
            var svg = captcha.Svg(t);
            return svg == null ? NotFound() : Content(svg, "image/svg+xml");
        }

        [HttpGet("/bayi-basvurusu")]
        public IActionResult Basvuru() => BasvuruSayfasi(new DealerApplication());

        [HttpPost("/bayi-basvurusu"), ValidateAntiForgeryToken, EnableRateLimiting("form")]
        public IActionResult Basvuru(DealerApplication b, string? web, string? kodBelirtec, string? kod)
        {
            if (!string.IsNullOrEmpty(web)) return Redirect("/bayi-basvurusu");
            if (!captcha.Dogrula(kodBelirtec, kod)) return BasvuruSayfasi(b, "Güvenlik kodu hatalı ya da süresi doldu. Lütfen yeni kodu girin.", false);
            var r = form.BasvuruKaydet(b);
            return BasvuruSayfasi(r.State ? new DealerApplication() : b, r.Message, r.State);
        }

        private IActionResult BasvuruSayfasi(DealerApplication f, string? sonuc = null, bool basarili = false)
        {
            var s = Seo("Bayilik Başvurusu", "Kare El Aletleri bayisi olun: başvuru formunu doldurun, B2B portalımızdan fiyat ve stok bilgisine ulaşın.", "/bayi-basvurusu");
            s.Yol.Add(("Bayilik Başvurusu", null));
            ViewData["KodBelirtec"] = captcha.Yeni();
            return View("Basvuru", new BasvuruModel { Form = f, Sonuc = sonuc, Basarili = basarili });
        }
    }
}
