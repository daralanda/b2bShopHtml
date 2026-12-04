using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using B2bShop.Plugin;
using System.Globalization;

namespace B2bShop.Infrastructure.Service.KatalogService
{
    /// <summary>
    /// b2b'deki kategori ve markaları vitrin tablolarına (Categories, Brands) aktarır.
    /// Yalnızca henüz aktarılmamış olanları ekler; vitrinde düzenlenmiş kayıtların üzerine yazmaz.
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
                shop.Categories.Add(k);
                shop.SaveChanges();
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
                shop.Brands.Add(m);
                mevcutMarka.Add(m);
                mSay++;
            }
            shop.SaveChanges();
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
                shop.ProductCategories.RemoveRange(shop.ProductCategories.Where(x => ids.Contains(x.CategoryId)));
                foreach (var alt in shop.Categories.Where(x => x.ParentId != null && ids.Contains(x.ParentId.Value)).ToList())
                    if (!ids.Contains(alt.Id)) alt.ParentId = null;
                shop.Categories.RemoveRange(silinecekKat);
            }

            var b2bMarkalar = b2b.Brands.Select(x => new { x.BrandId, x.Name }).ToList();
            var b2bMarkaIds = b2bMarkalar.Select(x => x.BrandId).ToHashSet();
            int mSil = 0;
            foreach (var m in b2bMarkalar.Count == 0 ? new List<Brand>() : shop.Brands.Where(x => x.B2bBrandId != null).ToList())
            {
                if (b2bMarkaIds.Contains(m.B2bBrandId!.Value)) continue;
                var ayniAd = b2bMarkalar.FirstOrDefault(x => (x.Name ?? "").Trim().ToUpper(Tr) == m.Name.Trim().ToUpper(Tr));
                if (ayniAd != null) { m.B2bBrandId = ayniAd.BrandId; continue; }
                shop.Brands.Remove(m);
                mSil++;
            }
            shop.SaveChanges();
            return (silinecekKat.Count, mSil);
        }
    }
}
