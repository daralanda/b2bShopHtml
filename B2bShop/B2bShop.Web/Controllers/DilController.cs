using B2bShop.Dal.Context;
using B2bShop.Plugin;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using LinqToDB;
using Microsoft.Extensions.Caching.Memory;

namespace B2bShop.Web.Controllers
{
    /// <summary>
    /// Dil seçimi ve çeviri sözlüğü (herkese açık). Çeviriler vitrin veritabanındadır, "Dil Yönetimi" panel ekranından düzenlenir.
    /// Sözlük anahtarı Türkçe metindir: arayüz yazıları + ürün/kategori/marka adları; istemde (ceviri.js) sayfaya uygulanır.
    /// </summary>
    [ApiController]
    [EnableRateLimiting("api")]
    [Route("api/LanguageApi/[action]")]
    public class DilController(ShopDbContext shop, IMemoryCache cache, B2bShop.Infrastructure.Service.OnbellekService.OnbellekAyari onbellek) : ControllerBase
    {
        public const string DillerAnahtar = "diller";
        public static string SozlukAnahtar(string lang) => "sozluk." + lang;

        private static JsonResult J(object o) => new(o, new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = null });
        private static string Norm(string? s) => string.Join(' ', (s ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        private TimeSpan Sure => onbellek.Sure;
        private List<(string Kod, string Ad)> Diller() => cache.GetOrCreate(DillerAnahtar, e =>
        {
            e.AbsoluteExpirationRelativeToNow = Sure;
            try { return shop.Languages.Where(x => x.IsActive).OrderBy(x => x.Queno).ToList().Select(x => (x.LanguageCode, x.LanguageName)).ToList(); }
            catch (Exception ex) { HataKaydi.Yaz(ex, "Diller okunamadı"); e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1); return new List<(string, string)> { ("tr", "Türkçe") }; }
        })!;

        [HttpGet]
        public IActionResult Active()
        {
            var liste = Diller();
            var cerez = (Request.Cookies["dil"] ?? "tr").ToLowerInvariant();
            return J(new { Current = liste.Any(x => x.Kod == cerez) ? cerez : "tr", Source = "tr", List = liste.Select(x => new { LanguageCode = x.Kod, LanguageName = x.Ad }) });
        }

        [HttpPost, HttpGet]
        public IActionResult SetLanguage([FromQuery] string? lang, [FromQuery] string? code)
        {
            var kod = (lang ?? code ?? "").Trim().ToLowerInvariant();
            if (!Diller().Any(x => x.Kod == kod)) return J(new { State = false });
            Response.Cookies.Append("dil", kod, new CookieOptions { Expires = DateTimeOffset.Now.AddYears(1), Path = "/", SameSite = SameSiteMode.Lax, Secure = Request.IsHttps, HttpOnly = false });
            return J(new { State = true });
        }

        [HttpGet]
        public IActionResult Dictionary(string lang)
        {
            lang = (lang ?? "").Trim().ToLowerInvariant();
            if (lang == "tr" || !Diller().Any(x => x.Kod == lang)) return J(new { Lang = lang, Items = new Dictionary<string, string>() });
            var sozluk = cache.GetOrCreate(SozlukAnahtar(lang), e =>
            {
                e.AbsoluteExpirationRelativeToNow = Sure;
                var d = new Dictionary<string, string>();
                try
                {
                    foreach (var x in shop.UiTranslations.Where(t => t.LanguageCode == lang && t.TargetText != null && t.TargetText != "").ToList()) d[Norm(x.SourceText)] = x.TargetText!;
                    // Ürün adları (UrunDto.Ad = Name.Trim()); ürünler b2b'den okunduğu için ad katalogdan alınır
                    var urunCeviri = shop.ProductTranslations.Where(t => t.LanguageCode == lang && t.ProductName != null && t.ProductName != "").ToDictionary(t => t.ProductId, t => t.ProductName!);
                    if (urunCeviri.Count > 0)
                        foreach (var u in HttpContext.RequestServices.GetRequiredService<B2bShop.Infrastructure.Service.KatalogService.IKatalogService>().TumUrunler().Concat(HttpContext.RequestServices.GetRequiredService<B2bShop.Infrastructure.Service.KatalogService.IKatalogService>().GizliUrunler()))
                            if (urunCeviri.TryGetValue(u.Id, out var en)) d.TryAdd(Norm(u.Ad), en);
                    var katCeviri = shop.CategoryTranslations.Where(t => t.LanguageCode == lang && t.CategoryName != null && t.CategoryName != "").ToDictionary(t => t.CategoryId, t => t.CategoryName!);
                    foreach (var c in shop.Categories.Select(x => new { x.Id, x.Name }).ToList())
                        if (katCeviri.TryGetValue(c.Id, out var en)) d[Norm(c.Name)] = en;
                    var sayfaCeviri = shop.PageTranslations.Where(t => t.LanguageCode == lang && t.Title != null && t.Title != "").ToDictionary(t => t.PageId, t => t.Title!);
                    foreach (var s in shop.ContentPages.Select(x => new { x.Id, x.Title }).ToList())
                        if (sayfaCeviri.TryGetValue(s.Id, out var en)) d[Norm(s.Title)] = en;
                    var markaCeviri = shop.BrandTranslations.Where(t => t.LanguageCode == lang && t.BrandName != null && t.BrandName != "").ToDictionary(t => t.BrandId, t => t.BrandName!);
                    foreach (var m in shop.Brands.Select(x => new { x.Id, x.Name }).ToList())
                        if (markaCeviri.TryGetValue(m.Id, out var en)) d[Norm(m.Name)] = en;
                }
                catch (Exception ex) { HataKaydi.Yaz(ex, "Çeviri sözlüğü okunamadı"); e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1); }
                return d;
            })!;
            Response.Headers.CacheControl = "public,max-age=60";
            return J(new { Lang = lang, Items = sozluk });
        }
    }
}
