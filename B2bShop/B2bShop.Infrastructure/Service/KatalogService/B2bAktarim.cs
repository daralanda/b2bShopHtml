using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using B2bShop.Plugin;
using LinqToDB;
using System.Globalization;

namespace B2bShop.Infrastructure.Service.KatalogService
{
    /// <summary>
    /// b2b'deki kategori ve markaları vitrin tablolarına (Categories, Brands) aktarır.
    /// Aktar yalnızca henüz aktarılmamış olanları ekler; aktarılmış kayıtları Guncelle yeniler.
    /// Aynı adlı b2b markaları tek marka olarak aktarılır.
    /// </summary>
    public static class B2bAktarim
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        public static (int Kategori, int Marka) Aktar(B2bViewContext b2b, ShopDbContext shop, Func<string?, string?> tamAdres)
        {
            var slugKat = shop.Categories.Select(x => x.Slug).ToHashSet();
            var mevcutKat = shop.Categories.Where(x => x.B2bCategoryId != null).ToDictionary(x => x.B2bCategoryId!.Value);
            var b2bKatlar = b2b.Categories.ToList();
            int kSay = 0, mSay = 0;

            string BenzersizSlug(string ad, HashSet<string> kullanilan, string onek, int id)
            {
                var s = Slug.Olustur(ad);
                if (s.Length == 0) s = onek + "-" + id;
                if (kullanilan.Contains(s)) s = s + "-" + id;
                kullanilan.Add(s);
                return s;
            }

            // Önce ana kategoriler, sonra alt kategoriler (üst Id eşleşsin diye)
            foreach (var c in b2bKatlar.OrderBy(x => x.ParentId == null ? 0 : 1).ThenBy(x => x.CategoryId))
            {
                if (mevcutKat.ContainsKey(c.CategoryId)) continue;
                int? ust = null;
                if (c.ParentId is int p)
                {
                    if (!mevcutKat.TryGetValue(p, out var u)) continue;   // üstü aktarılamadıysa atla
                    if (u.ParentId != null) continue;                       // 3. kırılım desteklenmez
                    ust = u.Id;
                }
                var ad = Slug.BaslikHarf(c.Name);
                var k = new Category
                {
                    Name = ad, ParentId = ust, B2bCategoryId = c.CategoryId, IsActive = c.IsActive,
                    Slug = BenzersizSlug(ad, slugKat, "kategori", c.CategoryId), UpdatedDate = DateTime.Now
                };
                shop.Ekle(k);
                mevcutKat[c.CategoryId] = k;
                kSay++;
            }

            var slugMarka = shop.Brands.Select(x => x.Slug).ToHashSet();
            var mevcutMarka = shop.Brands.ToList();
            foreach (var g in b2b.Brands.ToList().GroupBy(x => x.Name.Trim().ToUpper(Tr)))
            {
                if (g.Any(x => mevcutMarka.Any(m => m.B2bBrandId == x.BrandId)) || mevcutMarka.Any(m => m.Name.Trim().ToUpper(Tr) == g.Key)) continue;
                var ilk = g.OrderBy(x => string.IsNullOrEmpty(x.LogoUrl)).ThenBy(x => x.BrandId).First();
                var m = new Brand
                {
                    Name = ilk.Name.Trim(), B2bBrandId = ilk.BrandId, LogoUrl = tamAdres(ilk.LogoUrl), SortOrder = ilk.SortOrder ?? 0,
                    Slug = BenzersizSlug(ilk.Name, slugMarka, "marka", ilk.BrandId), UpdatedDate = DateTime.Now
                };
                shop.Ekle(m);
                mevcutMarka.Add(m);
                mSay++;
            }
            return (kSay, mSay);
        }

        /// <summary>
        /// Daha önce aktarılmış (b2b Id'si dolu) kayıtları b2b'deki güncel bilgiyle yeniler.
        /// Marka: ad, logo, sıra. Kategori: ad (b2b kategorisinde görsel ve sıra alanı yoktur).
        /// Slug, açıklama, SEO ve aktiflik korunur; b2b'de boş olan alan vitrindekini silmez.
        /// </summary>
        public static (int Kategori, int Marka) Guncelle(B2bViewContext b2b, ShopDbContext shop, Func<string?, string?> tamAdres)
        {
            int kSay = 0, mSay = 0;

            var b2bKatlar = b2b.Categories.ToDictionary(x => x.CategoryId);
            foreach (var k in shop.Categories.Where(x => x.B2bCategoryId != null).ToList())
            {
                if (!b2bKatlar.TryGetValue(k.B2bCategoryId!.Value, out var c) || string.IsNullOrWhiteSpace(c.Name)) continue;
                // Yalnızca büyük/küçük harf farkı değişiklik sayılmaz (aktarımda ad başlık harfine çevriliyor)
                if (k.Name.Trim().ToUpper(Tr) == c.Name.Trim().ToUpper(Tr)) continue;
                shop.Categories.Where(x => x.Id == k.Id)
                    .Set(x => x.Name, Slug.BaslikHarf(c.Name)).Set(x => x.UpdatedDate, DateTime.Now).Update();
                kSay++;
            }

            var b2bMarkalar = b2b.Brands.ToDictionary(x => x.BrandId);
            foreach (var m in shop.Brands.Where(x => x.B2bBrandId != null).ToList())
            {
                if (!b2bMarkalar.TryGetValue(m.B2bBrandId!.Value, out var b)) continue;
                var ad = string.IsNullOrWhiteSpace(b.Name) ? m.Name : b.Name.Trim();
                var logo = tamAdres(b.LogoUrl) ?? m.LogoUrl;
                var sira = b.SortOrder ?? m.SortOrder;
                if (ad == m.Name && logo == m.LogoUrl && sira == m.SortOrder) continue;
                shop.Brands.Where(x => x.Id == m.Id)
                    .Set(x => x.Name, ad).Set(x => x.LogoUrl, logo).Set(x => x.SortOrder, sira).Set(x => x.UpdatedDate, DateTime.Now).Update();
                mSay++;
            }
            return (kSay, mSay);
        }

        /// <summary>
        /// b2b'de sonradan silinen kategori ve markaları vitrinden de siler.
        /// Kategori: B2bCategoryId'si artık b2b'de olmayan kayıt silinir (ürün bağlantılarıyla birlikte);
        ///   altında vitrinde elle açılmış kategori varsa o alt kategori üst seviyeye alınır.
        /// Marka: B2bBrandId'si b2b'de yoksa ve b2b'de aynı adlı başka marka da yoksa silinir;
        ///   aynı adlı marka hâlâ varsa silinmez, o markanın Id'sine bağlanır.
        /// Vitrinde elle açılmış (b2b Id'si boş) kayıtlara dokunulmaz.
        /// </summary>
        public static (int Kategori, int Marka) SilinenleriTemizle(B2bViewContext b2b, ShopDbContext shop)
        {
            // Güvenlik: b2b'den hiç kayıt gelmezse (bağlantı/görünüm sorunu olabilir) o tür için silme yapılmaz
            var b2bKatIds = b2b.Categories.Select(x => x.CategoryId).ToHashSet();
            var silinecekKat = b2bKatIds.Count == 0 ? new List<Category>() : shop.Categories.Where(x => x.B2bCategoryId != null).ToList()
                .Where(x => !b2bKatIds.Contains(x.B2bCategoryId!.Value)).ToList();
            if (silinecekKat.Count > 0)
            {
                var ids = silinecekKat.Select(x => x.Id).ToList();
                using var tx = shop.BeginTransaction();
                shop.ProductCategories.Where(x => ids.Contains(x.CategoryId)).Delete();
                shop.Categories.Where(x => x.ParentId != null && ids.Contains(x.ParentId.Value) && !ids.Contains(x.Id)).Set(x => x.ParentId, (int?)null).Update();
                shop.Categories.Where(x => ids.Contains(x.Id)).Delete();
                tx.Commit();
            }

            var b2bMarkalar = b2b.Brands.Select(x => new { x.BrandId, x.Name }).ToList();
            var b2bMarkaIds = b2bMarkalar.Select(x => x.BrandId).ToHashSet();
            int mSil = 0;
            foreach (var m in b2bMarkalar.Count == 0 ? new List<Brand>() : shop.Brands.Where(x => x.B2bBrandId != null).ToList())
            {
                if (b2bMarkaIds.Contains(m.B2bBrandId!.Value)) continue;
                var ayniAd = b2bMarkalar.FirstOrDefault(x => (x.Name ?? "").Trim().ToUpper(Tr) == m.Name.Trim().ToUpper(Tr));
                if (ayniAd != null) { m.B2bBrandId = ayniAd.BrandId; shop.Update(m); continue; }
                shop.Delete(m);
                mSil++;
            }
            return (silinecekKat.Count, mSil);
        }
    }
}
