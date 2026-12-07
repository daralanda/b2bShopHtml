using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.ResponseDto;
using B2bShop.Plugin;
using LinqToDB;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;

namespace B2bShop.Infrastructure.Service.KatalogService
{
    public interface IKatalogService
    {
        IReadOnlyList<KategoriDto> AnaKategoriler();
        KategoriDto? Kategori(int id);
        KategoriDto? KategoriBul(string anaSlug, string? altSlug);
        IReadOnlyList<MarkaDto> Markalar();
        MarkaDto? MarkaBul(string slug);
        UrunDto? Urun(int id);
        UrunDto? UrunBul(string slug);
        IReadOnlyList<UrunDto> TumUrunler();
        IReadOnlyList<UrunDto> YeniUrunler(int adet);
        IReadOnlyList<UrunDto> BenzerUrunler(UrunDto urun, int adet);
        SayfaliSonuc<UrunDto> Ara(UrunFiltre f);
        UrunDto? UrunYonetim(int id);
        KategoriDto? KategoriYonetim(int id);
        MarkaDto? MarkaYonetim(int id);
        IReadOnlyList<KategoriDto> GizliKategoriler();
        IReadOnlyList<MarkaDto> GizliMarkalar();
        IReadOnlyList<UrunDto> GizliUrunler();
        /// <summary>USD ve EUR son alış/satış kurları (b2b, Site Ayarları'ndaki önbellek süresi kadar)</summary>
        IReadOnlyList<B2bShop.Dal.View.VwExchange> Kurlar();
        void Yenile();
    }

    /// <summary>
    /// Kategori, marka ve ürünler b2b view'lerinden okunur, vitrin veritabanındaki SEO ve çoklu kategori kayıtlarıyla
    /// birleştirilip bellekte tutulur (varsayılan 10 dk). Sayfalar veritabanına gitmeden hızlı açılır.
    /// </summary>
    public class KatalogService : IKatalogService
    {
        private readonly IServiceProvider sp;
        private readonly IMemoryCache cache;
        private readonly IConfiguration config;
        private readonly B2bShop.Infrastructure.Service.ResimKontrolService.IResimKontrolService resim;

        public KatalogService(IServiceProvider sp, IMemoryCache cache, IConfiguration config, B2bShop.Infrastructure.Service.ResimKontrolService.IResimKontrolService resim)
        {
            this.sp = sp; this.cache = cache; this.config = config; this.resim = resim;
            resim.Degisti += Yenile;   // eksik görsel bulununca katalog yeniden kurulur
        }

        private const string Anahtar = "katalog";
        private static readonly object Kilit = new();
        private static readonly CultureInfo Tr = new("tr-TR");

        private sealed class Veri
        {
            public List<KategoriDto> Kategoriler = new();
            public Dictionary<int, KategoriDto> KategoriId = new();
            public List<MarkaDto> Markalar = new();
            public Dictionary<string, MarkaDto> MarkaSlug = new();
            public List<UrunDto> Urunler = new();
            public Dictionary<int, UrunDto> UrunId = new();
            public Dictionary<string, UrunDto> UrunSlug = new();
            // Vitrinde gizlenenler (yalnızca yönetim panelinde görünür)
            public List<KategoriDto> GizliKategoriler = new();
            public List<MarkaDto> GizliMarkalar = new();
            public List<UrunDto> GizliUrunler = new();
        }

        private Veri V
        {
            get
            {
                if (cache.TryGetValue(Anahtar, out Veri? v) && v != null) return v;
                lock (Kilit)
                {
                    if (cache.TryGetValue(Anahtar, out v) && v != null) return v;
                    v = Yukle();
                                        cache.Set(Anahtar, v, sp.GetRequiredService<B2bShop.Infrastructure.Service.OnbellekService.OnbellekAyari>().Sure);
                    return v;
                }
            }
        }

        public void Yenile() => cache.Remove(Anahtar);

        public IReadOnlyList<B2bShop.Dal.View.VwExchange> Kurlar() => cache.GetOrCreate("kurlar", e =>
        {
            e.AbsoluteExpirationRelativeToNow = sp.GetRequiredService<B2bShop.Infrastructure.Service.OnbellekService.OnbellekAyari>().Sure;
            try
            {
                using var kapsam = sp.CreateScope();
                var b2b = kapsam.ServiceProvider.GetRequiredService<B2bViewContext>();
                var kodlar = new[] { "USD", "EUR" };
                return (IReadOnlyList<B2bShop.Dal.View.VwExchange>)b2b.Exchanges.Where(x => kodlar.Contains(x.CurrencyCode)).ToList()
                    .OrderBy(x => Array.IndexOf(kodlar, x.CurrencyCode)).ToList();
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex, "Döviz kurları okunamadı");
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
                return new List<B2bShop.Dal.View.VwExchange>();
            }
        })!;

        // Yönetim paneli: vitrinde gizlenenler dahil
        public UrunDto? UrunYonetim(int id) => Urun(id) ?? V.GizliUrunler.FirstOrDefault(x => x.Id == id);
        public KategoriDto? KategoriYonetim(int id) => Kategori(id) ?? V.GizliKategoriler.FirstOrDefault(x => x.Id == id);
        public MarkaDto? MarkaYonetim(int id) => V.Markalar.FirstOrDefault(x => x.Id == id) ?? V.GizliMarkalar.FirstOrDefault(x => x.Id == id);
        public IReadOnlyList<KategoriDto> GizliKategoriler() => V.GizliKategoriler;
        public IReadOnlyList<MarkaDto> GizliMarkalar() => V.GizliMarkalar;
        public IReadOnlyList<UrunDto> GizliUrunler() => V.GizliUrunler;

        private string? TamAdres(string? yol)
        {
            if (string.IsNullOrWhiteSpace(yol)) return null;
            if (yol.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return yol;
            var kok = (config["B2b:ResimAdresi"] ?? "").TrimEnd('/');
            return kok + "/" + yol.TrimStart('~', '/');
        }

        private static SeoDto Seo(SeoAlanlari? s, string varsayilanSlug) => s == null
            ? new SeoDto { Slug = varsayilanSlug }
            : new SeoDto { Slug = s.Slug, MetaTitle = s.MetaTitle, MetaDescription = s.MetaDescription, H1 = s.H1, Canonical = s.Canonical, OgImageUrl = s.OgImageUrl, NoIndex = s.NoIndex };

        private Veri Yukle()
        {
            var v = new Veri();
            try
            {
                using var kapsam = sp.CreateScope();
                var b2b = kapsam.ServiceProvider.GetRequiredService<B2bViewContext>();
                var shop = kapsam.ServiceProvider.GetRequiredService<ShopDbContext>();

                // Kategori ve marka tabloları boşsa (ilk kurulum) b2b'den aktarılır
                if (!shop.Categories.Any() && !shop.Brands.Any()) B2bAktarim.Aktar(b2b, shop, TamAdres);

                var urunSeo = shop.ProductSeos.ToDictionary(x => x.ProductId);
                var ekKategoriler = shop.ProductCategories.ToList().GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.ToList());

                // ---- Kategoriler (vitrin tablosu, 2 kırılım) ----
                var katlar = shop.Categories.ToList();
                foreach (var c in katlar)
                {
                    var k = new KategoriDto
                    {
                        Id = c.Id, UstId = c.ParentId, Ad = c.Name, Seviye = c.ParentId == null ? 1 : 2,
                        Aciklama = c.Description, Gorsel = c.ImageUrl, Sira = c.SortOrder, Seo = Seo(c, c.Slug), Gizli = !c.IsActive
                    };
                    (k.Gizli ? v.GizliKategoriler : v.Kategoriler).Add(k);
                }
                // Pasif ana kategorinin alt kategorileri de gizlenir
                var gizliIdler = v.GizliKategoriler.Select(x => x.Id).ToHashSet();
                foreach (var k in v.Kategoriler.Where(x => x.UstId is int ust && gizliIdler.Contains(ust)).ToList())
                { k.Gizli = true; v.Kategoriler.Remove(k); v.GizliKategoriler.Add(k); }
                v.KategoriId = v.Kategoriler.ToDictionary(x => x.Id);
                var tumKat = v.Kategoriler.Concat(v.GizliKategoriler).ToDictionary(x => x.Id);
                foreach (var k in tumKat.Values.Where(x => x.UstId != null))
                {
                    if (tumKat.TryGetValue(k.UstId!.Value, out var ust) && ust.UstId == null) { k.Ust = ust; if (!k.Gizli) ust.AltKategoriler.Add(k); }
                    else { k.Seviye = 1; k.UstId = null; }   // üstü yoksa ana kategori sayılır
                }
                foreach (var k in tumKat.Values)
                {
                    k.Url = k.Ust == null ? $"/kategori/{k.Seo.Slug}" : $"/kategori/{k.Ust.Seo.Slug}/{k.Seo.Slug}";
                    k.AltKategoriler = k.AltKategoriler.OrderBy(x => x.Sira).ThenBy(x => x.Ad, StringComparer.Create(Tr, true)).ToList();
                }
                // b2b kategori Id → vitrin kategorisi
                var b2bKat = katlar.Where(x => x.B2bCategoryId != null && v.KategoriId.ContainsKey(x.Id)).ToDictionary(x => x.B2bCategoryId!.Value, x => x.Id);

                // ---- Markalar (vitrin tablosu) ----
                foreach (var b in shop.Brands.ToList())
                {
                    var m = new MarkaDto
                    {
                        Id = b.Id, Ad = b.Name, Logo = !string.IsNullOrEmpty(b.LogoUrl) && resim.Var(b.LogoUrl) ? b.LogoUrl : null,
                        Sira = b.SortOrder, Aciklama = b.Description, Seo = Seo(b, b.Slug), Gizli = !b.IsActive, B2bId = b.B2bBrandId
                    };
                    m.Url = "/marka/" + m.Seo.Slug;
                    (m.Gizli ? v.GizliMarkalar : v.Markalar).Add(m);
                }
                v.Markalar = v.Markalar.OrderBy(x => x.Sira).ThenBy(x => x.Ad, StringComparer.Create(Tr, true)).ToList();
                v.MarkaSlug = v.Markalar.GroupBy(x => x.Seo.Slug).ToDictionary(g => g.Key, g => g.First());
                // b2b marka Id → vitrin markası: önce B2bBrandId, yoksa aynı ad (b2b'de aynı adlı birden fazla kayıt olabilir)
                var markaAd = v.Markalar.GroupBy(x => x.Ad.Trim().ToUpper(Tr)).ToDictionary(g => g.Key, g => g.First());
                var markaEsle = new Dictionary<int, MarkaDto>();
                foreach (var bb in b2b.Brands.ToList())
                {
                    var m = v.Markalar.FirstOrDefault(x => x.B2bId == bb.BrandId);
                    if (m == null && v.GizliMarkalar.Any(x => x.B2bId == bb.BrandId)) continue;   // marka pasifse ürün markasız görünür
                    if (m == null) markaAd.TryGetValue(bb.Name.Trim().ToUpper(Tr), out m);
                    if (m != null) markaEsle[bb.BrandId] = m;
                }

                // ---- Ürünler ----
                var gorseller = b2b.ProductImages.ToList().GroupBy(x => x.ProductId)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.SortOrder ?? 0).Select(x => TamAdres(x.ImageUrl)!).Where(x => x != null && resim.Var(x)).ToList());
                foreach (var p in b2b.Products.Where(x => x.IsActive).OrderByDescending(x => x.ProductId).ToList())
                {
                    urunSeo.TryGetValue(p.ProductId, out var s);
                    // Kategoriler: b2b'deki kategori + vitrinde eklenenler. Ana kategori: vitrinde "IsPrimary" işaretli, yoksa b2b'deki
                    var idler = new List<int>();
                    KategoriDto? ana = null;
                    ekKategoriler.TryGetValue(p.ProductId, out var ek);
                    int? b2bKatId = p.CategoryId is int bk && b2bKat.TryGetValue(bk, out var vk) ? vk : null;
                    if (b2bKatId is int bki) idler.Add(bki);
                    foreach (var e in (ek ?? new()).OrderBy(x => x.SortOrder))
                        if (v.KategoriId.ContainsKey(e.CategoryId) && !idler.Contains(e.CategoryId)) idler.Add(e.CategoryId);
                    var birincil = ek?.FirstOrDefault(x => x.IsPrimary && v.KategoriId.ContainsKey(x.CategoryId));
                    if (birincil != null) ana = v.KategoriId[birincil.CategoryId];
                    else if (idler.Count > 0) ana = v.KategoriId[idler[0]];
                    var u = new UrunDto
                    {
                        Id = p.ProductId, Kod = p.Code ?? "", Ad = p.Name.Trim(), Aciklama = p.Description, KisaAciklama = s?.ShortDescription,
                        MarkaId = p.BrandId is int mb && markaEsle.TryGetValue(mb, out var mm) ? mm.Id : null,
                        Marka = p.BrandId is int mb2 && markaEsle.TryGetValue(mb2, out var mm2) ? mm2 : null,
                        AnaKategori = ana, KategoriIdler = idler, B2bKategoriId = b2bKatId, Yeni = s?.IsNew ?? false,
                        Gorseller = gorseller.TryGetValue(p.ProductId, out var gl) ? gl : new(),
                        Seo = Seo(s, Slug.IdIle(p.Name, p.ProductId))
                    };
                    u.Url = "/" + u.Seo.Slug;
                    if (s != null && !s.IsVisible) { u.Gizli = true; v.GizliUrunler.Add(u); continue; }
                    v.Urunler.Add(u);
                }
                // Hiç "yeni" işaretli ürün yoksa en son eklenen 12 ürün yeni sayılır
                if (!v.Urunler.Any(x => x.Yeni)) foreach (var u in v.Urunler.Take(12)) u.Yeni = true;

                v.UrunId = v.Urunler.ToDictionary(x => x.Id);
                v.UrunSlug = v.Urunler.GroupBy(x => x.Seo.Slug).ToDictionary(g => g.Key, g => g.First());

                // Ürün sayıları (ana kategori, alt kategorilerdekileri de kapsar)
                foreach (var k in v.Kategoriler)
                {
                    var kapsam2 = new HashSet<int>(k.AltKategoriler.Select(x => x.Id)) { k.Id };
                    k.UrunSayisi = v.Urunler.Count(u => u.KategoriIdler.Any(kapsam2.Contains));
                }
                foreach (var m in v.Markalar) m.UrunSayisi = v.Urunler.Count(u => u.MarkaId == m.Id);

                // Görsellerin sunucuda olup olmadığı arka planda kontrol edilir (yalnızca bilinmeyenler)
                resim.Kontrol(b2b.ProductImages.Select(x => x.ImageUrl).ToList().Select(TamAdres)
                    .Concat(b2b.Brands.Select(x => x.LogoUrl).ToList().Select(TamAdres)).Where(x => x != null)!);
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex, "Katalog yüklenemedi");
            }
            return v;
        }

        public IReadOnlyList<KategoriDto> AnaKategoriler() =>
            V.Kategoriler.Where(x => x.Seviye == 1).OrderBy(x => x.Sira).ThenBy(x => x.Ad, StringComparer.Create(Tr, true)).ToList();

        public KategoriDto? Kategori(int id) => V.KategoriId.GetValueOrDefault(id);

        public KategoriDto? KategoriBul(string anaSlug, string? altSlug)
        {
            var ana = V.Kategoriler.FirstOrDefault(x => x.Seviye == 1 && x.Seo.Slug == anaSlug);
            if (ana == null || string.IsNullOrEmpty(altSlug)) return ana;
            return ana.AltKategoriler.FirstOrDefault(x => x.Seo.Slug == altSlug);
        }

        public IReadOnlyList<MarkaDto> Markalar() => V.Markalar;
        public MarkaDto? MarkaBul(string slug) => V.MarkaSlug.GetValueOrDefault(slug);
        public UrunDto? Urun(int id) => V.UrunId.GetValueOrDefault(id);
        public IReadOnlyList<UrunDto> TumUrunler() => V.Urunler;

        /// <summary>Slug ile bulunamazsa sondaki Id'ye bakılır (eski/değişmiş adresler; çağıran 301 ile doğru adrese yönlendirir)</summary>
        public UrunDto? UrunBul(string slug)
        {
            if (V.UrunSlug.TryGetValue(slug, out var u)) return u;
            return Slug.SondakiId(slug) is int id ? Urun(id) : null;
        }

        public IReadOnlyList<UrunDto> YeniUrunler(int adet) => V.Urunler.Where(x => x.Yeni).Take(adet).ToList();

        public IReadOnlyList<UrunDto> BenzerUrunler(UrunDto urun, int adet) =>
            V.Urunler.Where(x => x.Id != urun.Id)
                .OrderByDescending(x => x.KategoriIdler.Intersect(urun.KategoriIdler).Any())
                .ThenByDescending(x => x.MarkaId == urun.MarkaId)
                .Take(adet).ToList();

        public SayfaliSonuc<UrunDto> Ara(UrunFiltre f)
        {
            IEnumerable<UrunDto> q = V.Urunler;
            if (f.KategoriId is int kid && V.KategoriId.TryGetValue(kid, out var kat))
            {
                var kapsam = new HashSet<int>(kat.AltKategoriler.Select(x => x.Id)) { kat.Id };
                q = q.Where(u => u.KategoriIdler.Any(kapsam.Contains));
            }
            if (f.MarkaIdler.Count > 0) q = q.Where(u => u.MarkaId is int m && f.MarkaIdler.Contains(m));
            if (!string.IsNullOrWhiteSpace(f.Arama))
            {
                var kelimeler = f.Arama.Trim().ToLower(Tr).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                q = q.Where(u =>
                {
                    var metin = (u.Ad + " " + u.Kod + " " + u.Marka?.Ad).ToLower(Tr);
                    return kelimeler.All(metin.Contains);
                });
            }
            var karsilastir = StringComparer.Create(Tr, true);
            q = f.Sirala switch
            {
                "ad" => q.OrderBy(x => x.Ad, karsilastir),
                "ad-desc" => q.OrderByDescending(x => x.Ad, karsilastir),
                "kod" => q.OrderBy(x => x.Kod, karsilastir),
                _ => q   // varsayılan: en yeni
            };
            var liste = q.ToList();
            var boyut = f.Boyut is 24 or 48 or 96 ? f.Boyut : 24;
            var sonuc = new SayfaliSonuc<UrunDto> { Toplam = liste.Count, Boyut = boyut };
            sonuc.Sayfa = Math.Clamp(f.Sayfa, 1, sonuc.SayfaSayisi);
            sonuc.Liste = liste.Skip((sonuc.Sayfa - 1) * boyut).Take(boyut).ToList();
            return sonuc;
        }
    }
}
