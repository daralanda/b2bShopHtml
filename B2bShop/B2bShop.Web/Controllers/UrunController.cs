using B2bShop.Infrastructure.ResponseDto;
using B2bShop.Infrastructure.Service.KatalogService;
using B2bShop.Infrastructure.Service.YonetimService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers
{
    /// <summary>
    /// Ürün listeleri ve ürün detayı. SEO adresleri:
    ///   /urunler · /kategori/{ana} · /kategori/{ana}/{alt} · /marka/{slug} · /{urun-slug}
    /// Filtreler sorgu dizesinde: ?marka=1,2&amp;q=&amp;sirala=ad&amp;boyut=48&amp;sayfa=2
    /// </summary>
    public class UrunController(IKatalogService katalog) : VitrinController
    {
        [HttpGet("/urunler")]
        public IActionResult Liste(string? marka, string? q, string? sirala, int boyut = 24, int sayfa = 1)
        {
            var m = ListeModeli(null, null, marka, q, sirala, boyut, sayfa, "/urunler");
            m.Baslik = string.IsNullOrWhiteSpace(q) ? "Ürünler" : $"\"{q}\" arama sonuçları";
            var s = Seo(m.Baslik, $"Kare El Aletleri ürün kataloğu: {m.Sonuc.Toplam} ürün. El aletleri, elektrikli aletler ve hırdavat.", m.Adres(sayfa: m.Sonuc.Sayfa, marka: "", sirala: "", boyut: 24, q: ""), "urunler");
            ListeSeo(s, m, !string.IsNullOrWhiteSpace(q) || m.SeciliMarkalar.Count > 0);   // arama/filtre sonuçları indekslenmez
            s.Yol.Add(("Ürünler", "/urunler"));
            if (!string.IsNullOrWhiteSpace(q)) s.Yol.Add((m.Baslik, null));
            return View("Liste", m);
        }

        [HttpGet("/kategori/{ana}/{alt?}")]
        public IActionResult Kategori(string ana, string? alt, string? marka, string? q, string? sirala, int boyut = 24, int sayfa = 1)
        {
            var k = katalog.KategoriBul(ana, alt);
            if (k == null) return Bulunamadi();
            var m = ListeModeli(k, null, marka, q, sirala, boyut, sayfa, k.Url);
            m.Baslik = string.IsNullOrWhiteSpace(k.Seo.H1) ? k.Ad : k.Seo.H1!;
            m.Aciklama = k.Aciklama;
            var s = Seo($"{k.Ad} Ürünleri", k.Aciklama ?? $"{k.Ad} kategorisinde {k.UrunSayisi} ürün. Kare El Aletleri güvencesiyle.", m.Adres(sayfa: m.Sonuc.Sayfa, marka: "", sirala: "", boyut: 24, q: ""), "urunler");
            SeoUygula(s, k.Seo);
            ListeSeo(s, m, m.SeciliMarkalar.Count > 0 || !string.IsNullOrWhiteSpace(q));
            s.Yol.Add(("Ürünler", "/urunler"));
            if (k.Ust != null) s.Yol.Add((k.Ust.Ad, k.Ust.Url));
            s.Yol.Add((k.Ad, k.Url));
            return View("Liste", m);
        }

        [HttpGet("/marka/{slug}")]
        public IActionResult Marka(string slug, string? q, string? sirala, int boyut = 24, int sayfa = 1)
        {
            var mk = katalog.MarkaBul(slug);
            if (mk == null) return Bulunamadi();
            var m = ListeModeli(null, mk, null, q, sirala, boyut, sayfa, mk.Url);
            m.Baslik = string.IsNullOrWhiteSpace(mk.Seo.H1) ? mk.Ad : mk.Seo.H1!;
            m.Aciklama = mk.Aciklama;
            var s = Seo($"{mk.Ad} Ürünleri", mk.Aciklama ?? $"{mk.Ad} markalı {mk.UrunSayisi} ürün. Kare El Aletleri yetkili satıcı.", m.Adres(sayfa: m.Sonuc.Sayfa, sirala: "", boyut: 24, q: ""), "markalar");
            SeoUygula(s, mk.Seo);
            if (mk.Logo != null && s.OgResim == null) s.OgResim = mk.Logo;
            ListeSeo(s, m, !string.IsNullOrWhiteSpace(q));
            s.Yol.Add(("Markalar", "/markalar"));
            s.Yol.Add((mk.Ad, mk.Url));
            return View("Liste", m);
        }

        [HttpGet("/markalar")]
        public IActionResult Markalar()
        {
            var s = Seo("Markalarımız", "Kare El Aletleri'nde bulunan el aleti, elektrikli alet ve hırdavat markaları.", "/markalar", "markalar");
            s.Yol.Add(("Markalar", null));
            return View(katalog.Markalar().Where(x => x.UrunSayisi > 0).ToList());
        }

        /// <summary>
        /// Kök adres: /{slug} önce içerik sayfası (/hakkimizda), yoksa ürün (/formak-gres-pompasi-500cc-7839).
        /// Sabit adresler (/urunler, /iletisim, /kategori/... ) her zaman önceliklidir; dosya adları (nokta içeren) eşleşmez.
        /// </summary>
        [HttpGet("/{slug:regex(^[[a-z0-9-]]+$)}", Order = 100)]
        public IActionResult KokAdres(string slug)
        {
            var p = Icerik.Sayfa(slug);
            if (p != null)
            {
                p = SayfaCevir(p);
                var sp = Seo(p.Title, p.Content, "/" + p.Slug, p.FooterGroup == 1 ? "kurumsal" : "");
                SeoUygula(sp, new() { MetaTitle = p.MetaTitle, MetaDescription = p.MetaDescription, Canonical = p.Canonical, OgImageUrl = p.OgImageUrl, NoIndex = p.NoIndex });
                sp.Yol.Add((p.Title, null));
                return View("~/Views/Icerik/Sayfa.cshtml", p);
            }
            return Detay(slug);
        }

        /// <summary>Seçili dil (dil çerezi) için sayfa çevirisi varsa başlık/içerik/meta değiştirilir; boş alanlar Türkçe kalır. Önbellekteki asıl kayıt değişmez (kopya döner).</summary>
        private B2bShop.Dal.Entity.ContentPage SayfaCevir(B2bShop.Dal.Entity.ContentPage p)
        {
            var dil = (Request.Cookies["dil"] ?? "tr").ToLowerInvariant();
            if (dil == "tr" || dil.Length > 10) return p;
            var t = HttpContext.RequestServices.GetRequiredService<B2bShop.Dal.Context.ShopDbContext>().PageTranslations
                .FirstOrDefault(x => x.LanguageCode == dil && x.PageId == p.Id);
            if (t == null) return p;
            string? Dolu(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
            return new B2bShop.Dal.Entity.ContentPage
            {
                Id = p.Id, Slug = p.Slug, FooterGroup = p.FooterGroup, SortOrder = p.SortOrder, IsActive = p.IsActive,
                Canonical = p.Canonical, OgImageUrl = p.OgImageUrl, NoIndex = p.NoIndex, UpdatedDate = p.UpdatedDate,
                Title = Dolu(t.Title) ?? p.Title, Content = Dolu(t.Content) ?? p.Content,
                MetaTitle = Dolu(t.MetaTitle) ?? p.MetaTitle, MetaDescription = Dolu(t.MetaDescription) ?? p.MetaDescription,
                H1 = Dolu(t.Title) != null ? null : p.H1
            };
        }

        /// <summary>Eski ürün adresi (/urun/...) → yeni adres 301</summary>
        [HttpGet("/urun/{slug}")]
        public IActionResult EskiUrun(string slug) => katalog.UrunBul(slug) is { } u ? RedirectPermanent(u.Url) : Bulunamadi();

        [NonAction]
        public IActionResult Detay(string slug)
        {
            var u = katalog.UrunBul(slug);
            if (u == null) return Bulunamadi();
            if (u.Seo.Slug != slug) return RedirectPermanent(u.Url);   // eski/yanlış adres → doğru adrese 301

            var a = Icerik.Ayarlar();
            var baslik = string.IsNullOrWhiteSpace(u.Seo.H1) ? u.Ad : u.Seo.H1!;
            var aciklama = u.KisaAciklama ?? u.Aciklama ?? $"{u.Ad} ({u.Kod}) — {u.Marka?.Ad} {u.AnaKategori?.Ad}. Fiyat ve stok bilgisi için bayi girişi yapın.";
            // Canonical her zaman ürün adresi: ürün birden fazla kategoride olsa da tek adres
            var s = Seo(u.Ad + (u.Marka != null ? " — " + u.Marka.Ad : ""), aciklama, u.Url, "urunler");
            s.OgTur = "product";
            s.OgResim = u.Gorsel;
            SeoUygula(s, u.Seo);
            s.Yol.Add(("Ürünler", "/urunler"));
            if (u.AnaKategori?.Ust != null) s.Yol.Add((u.AnaKategori.Ust.Ad, u.AnaKategori.Ust.Url));
            if (u.AnaKategori != null) s.Yol.Add((u.AnaKategori.Ad, u.AnaKategori.Url));
            s.Yol.Add((u.Ad, u.Url));

            // Product şeması: fiyat olmadığı için "offers" yok (Google bunu hata değil uyarı sayar)
            s.JsonLd.Add(new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org", ["@type"] = "Product",
                ["name"] = u.Ad, ["sku"] = u.Kod, ["mpn"] = u.Kod,
                ["description"] = Kisalt(u.Aciklama ?? aciklama, 500),
                ["image"] = u.Gorseller.Count > 0 ? u.Gorseller : null,
                ["brand"] = u.Marka == null ? null : new Dictionary<string, string> { ["@type"] = "Brand", ["name"] = u.Marka.Ad },
                ["category"] = u.AnaKategori?.Ad,
                ["url"] = Mutlak(u.Url)
            });

            return View("~/Views/Urun/Detay.cshtml", new UrunDetayModel
            {
                Urun = u,
                Kategoriler = u.KategoriIdler.Select(katalog.Kategori).Where(x => x != null).Cast<KategoriDto>().ToList(),
                Benzerler = katalog.BenzerUrunler(u, 12),
                B2bAdres = a.B2bUrl
            });
        }

        /// <summary>Header araması: ürün adı, kodu ve markada arar; ilk 8 sonuç ve toplam (fiyat/stok yok)</summary>
        [HttpGet("/api/arama"), Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("api")]
        public IActionResult Arama(string? q)
        {
            q = (q ?? "").Trim();
            if (q.Length < 2) return Json(new { toplam = 0, liste = Array.Empty<object>() });
            var s = katalog.Ara(new UrunFiltre { Arama = q, Boyut = 24, Sayfa = 1 });
            return Json(new
            {
                toplam = s.Toplam,
                liste = s.Liste.Take(8).Select(u => new { u.Id, u.Ad, u.Kod, Marka = u.Marka?.Ad, Gorsel = u.Gorsel ?? "/assets/images/urun-yok.svg", u.Url })
            });
        }

        /// <summary>Hızlı önizleme modalı için ürün bilgisi (fiyat/stok yok)</summary>
        [HttpGet("/api/urun/{id:int}"), Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("api")]
        [ResponseCache(Duration = 300)]
        public IActionResult Onizle(int id)
        {
            var u = katalog.Urun(id);
            if (u == null) return NotFound();
            return Json(new
            {
                u.Id, u.Kod, u.Ad, u.Url, u.Yeni, u.Gorseller,
                AciklamaHtml = IcerikTemizleyici.UrunAciklama(string.IsNullOrWhiteSpace(u.KisaAciklama) ? u.Aciklama : u.KisaAciklama, Ayar["B2b:ResimAdresi"]),
                Marka = u.Marka == null ? null : new { u.Marka.Ad, u.Marka.Url },
                Kategoriler = u.KategoriIdler.Select(katalog.Kategori).Where(x => x != null).Select(x => new { x!.Ad, x.Url })
            });
        }

        // ---------- yardımcılar ----------
        private UrunListeModel ListeModeli(KategoriDto? k, MarkaDto? mk, string? marka, string? q, string? sirala, int boyut, int sayfa, string temel)
        {
            var secili = (marka ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x, out var i) ? i : 0).Where(x => x > 0).Distinct().ToList();
            var filtre = new UrunFiltre
            {
                KategoriId = k?.Id, Arama = q, Sirala = sirala ?? "", Boyut = boyut, Sayfa = sayfa,
                MarkaIdler = mk != null ? new List<int> { mk.Id } : secili
            };
            var sonuc = katalog.Ara(filtre);
            // Filtre listesi: seçili kategorideki markalar (marka sayfasında marka filtresi gösterilmez)
            var markalar = mk != null ? new List<MarkaDto>()
                : k == null && string.IsNullOrWhiteSpace(q) ? katalog.Markalar().Where(x => x.UrunSayisi > 0).ToList()
                : katalog.TumUrunler().Where(u => (k == null || KategoriIcinde(u, k)) && Ara(u, q)).Where(u => u.Marka != null)
                        .GroupBy(u => u.Marka!).Select(g => new MarkaDto { Id = g.Key.Id, Ad = g.Key.Ad, Url = g.Key.Url, UrunSayisi = g.Count() })
                        .OrderBy(x => x.Ad).ToList();
            return new UrunListeModel
            {
                Kategori = k, Marka = mk, Kategoriler = katalog.AnaKategoriler(), Markalar = markalar,
                SeciliMarkalar = mk != null ? new() : secili, Arama = q, Sirala = sirala ?? "", Sonuc = sonuc, TemelAdres = temel
            };
        }

        private static bool KategoriIcinde(UrunDto u, KategoriDto k) =>
            u.KategoriIdler.Contains(k.Id) || k.AltKategoriler.Any(a => u.KategoriIdler.Contains(a.Id));

        private static bool Ara(UrunDto u, string? q)
        {
            if (string.IsNullOrWhiteSpace(q)) return true;
            var tr = new System.Globalization.CultureInfo("tr-TR");
            var metin = (u.Ad + " " + u.Kod + " " + u.Marka?.Ad).ToLower(tr);
            return q.Trim().ToLower(tr).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(metin.Contains);
        }

        /// <summary>Sayfalı listelerde önceki/sonraki adresler, 2. sayfadan itibaren başlığa sayfa no; filtreli/aramalı sayfalar noindex</summary>
        private static void ListeSeo(SayfaSeo s, UrunListeModel m, bool indekslenmesin)
        {
            if (m.Sonuc.Sayfa > 1) { s.Baslik += $" — Sayfa {m.Sonuc.Sayfa}"; }
            if (m.Sonuc.Sayfa > 1) s.OncekiSayfa = m.Adres(sayfa: m.Sonuc.Sayfa - 1);
            if (m.Sonuc.Sayfa < m.Sonuc.SayfaSayisi) s.SonrakiSayfa = m.Adres(sayfa: m.Sonuc.Sayfa + 1);
            if (indekslenmesin || !string.IsNullOrEmpty(m.Sirala) || m.Sonuc.Boyut != 24) s.NoIndex = true;
        }
    }
}
