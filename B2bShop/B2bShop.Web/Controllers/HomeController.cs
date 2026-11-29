using B2bShop.Infrastructure.Service.KatalogService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers
{
    public class HomeController(IKatalogService katalog) : VitrinController
    {
        [HttpGet("/")]
        public IActionResult Index()
        {
            var a = Icerik.Ayarlar();
            var s = Seo(a.DefaultMetaTitle ?? a.CompanyName, a.DefaultMetaDescription, "/", "anasayfa");
            s.OgResim = Mutlak(a.LogoUrl);
            // Arama motoru: firma (Organization) ve site içi arama (WebSite + SearchAction)
            s.JsonLd.Add(new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org", ["@type"] = "Organization", ["name"] = a.CompanyName, ["url"] = Kok,
                ["logo"] = Mutlak(a.LogoUrl), ["telephone"] = a.Phone, ["email"] = a.Email,
                ["address"] = a.Address == null ? null : new Dictionary<string, object> { ["@type"] = "PostalAddress", ["streetAddress"] = a.Address, ["addressCountry"] = "TR" }
            });
            s.JsonLd.Add(new Dictionary<string, object>
            {
                ["@context"] = "https://schema.org", ["@type"] = "WebSite", ["name"] = a.CompanyName, ["url"] = Kok,
                ["potentialAction"] = new Dictionary<string, object>
                {
                    ["@type"] = "SearchAction", ["target"] = Kok + "/urunler?q={search_term_string}", ["query-input"] = "required name=search_term_string"
                }
            });

            return View(new AnasayfaModel
            {
                Sliderlar = Icerik.Sliderlar(),
                UstBannerlar = Icerik.Bannerlar(1),
                AltBannerlar = Icerik.Bannerlar(2),
                Kategoriler = katalog.AnaKategoriler(),
                YeniUrunler = katalog.YeniUrunler(12),
                Markalar = katalog.Markalar().Where(x => x.UrunSayisi > 0).ToList()
            });
        }

        [HttpGet("/hata/{kod:int?}")]
        public IActionResult Hata(int? kod)
        {
            if (kod == 404) return Bulunamadi();
            Seo("Bir hata oluştu", null, "/").NoIndex = true;
            Response.StatusCode = kod ?? 500;
            return View("~/Views/Shared/Hata.cshtml");
        }
    }
}
