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
    }
}
