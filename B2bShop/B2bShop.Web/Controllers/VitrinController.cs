using B2bShop.Infrastructure.ResponseDto;
using B2bShop.Infrastructure.Service.IcerikService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers
{
    /// <summary>Tüm vitrin controller'larının tabanı: SEO bilgisini hazırlar (ViewData["Seo"]).</summary>
    public abstract class VitrinController : Controller
    {
        protected IIcerikService Icerik => HttpContext.RequestServices.GetRequiredService<IIcerikService>();
        protected IConfiguration Ayar => HttpContext.RequestServices.GetRequiredService<IConfiguration>();

        /// <summary>Sitenin kök adresi (canonical, sitemap, Open Graph için mutlak adres)</summary>
        protected string Kok => (Ayar["Site:Adres"] is { Length: > 0 } a ? a : $"{Request.Scheme}://{Request.Host}").TrimEnd('/');
        protected string Mutlak(string? yol) => string.IsNullOrEmpty(yol) ? Kok : yol.StartsWith("http") ? yol : Kok + (yol.StartsWith('/') ? "" : "/") + yol;

        protected SayfaSeo Seo(string baslik, string? aciklama, string canonicalYol, string aktifMenu = "")
        {
            var s = new SayfaSeo
            {
                Baslik = baslik,
                Aciklama = Kisalt(aciklama, 160),
                Canonical = Mutlak(canonicalYol),
                AktifMenu = aktifMenu
            };
            ViewData["Seo"] = s;
            return s;
        }

        /// <summary>Panelde girilen SEO alanları varsa onları uygular (boş olanlar varsayılanda kalır)</summary>
        protected void SeoUygula(SayfaSeo s, SeoDto d)
        {
            if (!string.IsNullOrWhiteSpace(d.MetaTitle)) s.Baslik = d.MetaTitle!;
            if (!string.IsNullOrWhiteSpace(d.MetaDescription)) s.Aciklama = d.MetaDescription;
            if (!string.IsNullOrWhiteSpace(d.Canonical)) s.Canonical = Mutlak(d.Canonical);
            if (!string.IsNullOrWhiteSpace(d.OgImageUrl)) s.OgResim = Mutlak(d.OgImageUrl);
            if (d.NoIndex) s.NoIndex = true;
        }

        /// <summary>HTML etiketlerini ve fazla boşluğu atıp metni kelime sınırında kısaltır (meta description)</summary>
        public static string? Kisalt(string? metin, int uzunluk)
        {
            if (string.IsNullOrWhiteSpace(metin)) return null;
            var s = System.Text.RegularExpressions.Regex.Replace(metin, "<[^>]+>", " ");
            s = System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ")).Trim();
            if (s.Length <= uzunluk) return s;
            var kes = s[..uzunluk];
            var bosluk = kes.LastIndexOf(' ');
            return (bosluk > uzunluk / 2 ? kes[..bosluk] : kes).TrimEnd(',', '.', ' ') + "…";
        }

        /// <summary>Sayfa yoksa önce 301 yönlendirme tablosuna bakılır, yoksa 404 sayfası</summary>
        protected IActionResult Bulunamadi()
        {
            var y = Icerik.Yonlendirme(Request.Path.Value ?? "/");
            if (y != null) return y.StatusCode == 302 ? Redirect(y.NewUrl) : RedirectPermanent(y.NewUrl);
            Seo("Sayfa Bulunamadı", null, Request.Path).NoIndex = true;
            Response.StatusCode = 404;
            return View("~/Views/Shared/Bulunamadi.cshtml");
        }
    }
}
