using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using B2bShop.Plugin;
using LinqToDB;
using Microsoft.Extensions.Caching.Memory;

namespace B2bShop.Infrastructure.Service.IcerikService
{
    public interface IIcerikService
    {
        SiteSetting Ayarlar();
        IReadOnlyList<ContentPage> Sayfalar();
        ContentPage? Sayfa(string slug);
        IReadOnlyList<Slider> Sliderlar();
        IReadOnlyList<Banner> Bannerlar(byte konum);
        IReadOnlyList<Catalog> Kataloglar();
        Catalog? Katalog(string slug);
        IReadOnlyList<SocialLink> SosyalMedya();
        UrlRedirect? Yonlendirme(string yol);
        void Yenile();
    }

    /// <summary>Vitrin veritabanındaki içerik (ayarlar, sayfalar, slider, banner, katalog, yönlendirme). Site Ayarları'ndaki önbellek süresi kadar önbellekte.</summary>
    public class IcerikService(ShopDbContext db, IMemoryCache cache, B2bShop.Infrastructure.Service.OnbellekService.OnbellekAyari onbellek) : IIcerikService
    {
        private const string On = "icerik:";

        private T Al<T>(string ad, Func<T> yukle, T bos)
        {
            return cache.GetOrCreate(On + ad, e =>
            {
                e.AbsoluteExpirationRelativeToNow = onbellek.Sure;
                try { return yukle(); }
                catch (Exception ex) { HataKaydi.Yaz(ex, "İçerik yüklenemedi: " + ad); e.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30); return bos; }
            })!;
        }

        public SiteSetting Ayarlar() => Al("ayar", () => db.SiteSettings.OrderBy(x => x.Id).FirstOrDefault() ?? new SiteSetting { CompanyName = "Kare El Aletleri" },
            new SiteSetting { CompanyName = "Kare El Aletleri" });

        public IReadOnlyList<ContentPage> Sayfalar() => Al<IReadOnlyList<ContentPage>>("sayfa",
            () => db.ContentPages.Where(x => x.IsActive).OrderBy(x => x.FooterGroup).ThenBy(x => x.SortOrder).ToList(), new List<ContentPage>());

        public ContentPage? Sayfa(string slug) => Sayfalar().FirstOrDefault(x => x.Slug == slug);

        public IReadOnlyList<Slider> Sliderlar() => Al<IReadOnlyList<Slider>>("slider",
            () => db.Sliders.Where(x => x.IsActive).OrderBy(x => x.SortOrder).ToList(), new List<Slider>());

        public IReadOnlyList<Banner> Bannerlar(byte konum) => Al<IReadOnlyList<Banner>>("banner",
            () => db.Banners.Where(x => x.IsActive).OrderBy(x => x.SortOrder).ToList(), new List<Banner>())
            .Where(x => x.Position == konum).ToList();

        public IReadOnlyList<Catalog> Kataloglar() => Al<IReadOnlyList<Catalog>>("katalog",
            () => db.Catalogs.Where(x => x.IsActive).OrderBy(x => x.SortOrder).ToList(), new List<Catalog>());

        public Catalog? Katalog(string slug) => Kataloglar().FirstOrDefault(x => x.Slug == slug);

        public IReadOnlyList<SocialLink> SosyalMedya() => Al<IReadOnlyList<SocialLink>>("sosyal",
            () => db.SocialLinks.Where(x => x.IsActive).OrderBy(x => x.SortOrder).ToList(), new List<SocialLink>());

        public UrlRedirect? Yonlendirme(string yol)
        {
            var liste = Al("yonlendirme", () => db.UrlRedirects.ToList()
                .GroupBy(x => x.OldUrl.TrimEnd('/').ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First()), new Dictionary<string, UrlRedirect>());
            if (!liste.TryGetValue(yol.TrimEnd('/').ToLowerInvariant(), out var y)) return null;
            try { var yid = y.Id; db.UrlRedirects.Where(x => x.Id == yid).Set(x => x.HitCount, x => x.HitCount + 1).Update(); } catch { }
            return y;
        }

        public void Yenile()
        {
            foreach (var a in new[] { "ayar", "sayfa", "slider", "banner", "katalog", "yonlendirme", "sosyal" }) cache.Remove(On + a);
        }
    }
}
