using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.ResponseDto;
using B2bShop.Infrastructure.Service.IcerikService;
using B2bShop.Infrastructure.Service.KatalogService;
using B2bShop.Plugin;
using LinqToDB;

namespace B2bShop.Infrastructure.Service.YonetimService
{
    /// <summary>
    /// Yönetim paneli veri işlemleri. Tablo kayıtları için genel ekle/güncelle/sil (Id'li tüm varlıklar),
    /// kategori/marka kuralları, ürün SEO ve çoklu kategori, b2b aktarımı, kullanıcı ve rol yetkileri.
    /// Her yazmadan sonra vitrin önbelleği yenilenir.
    /// </summary>
    public interface IYonetimService
    {
        List<T> Liste<T>() where T : class;
        T? Getir<T>(int id) where T : class;
        ResultDto<T> Kaydet<T>(T kayit, int id) where T : class;
        ResultDto<T> Sil<T>(int id) where T : class;

        ProductSeo UrunSeo(int urunId);
        List<ProductCategory> UrunKategorileri(int urunId);
        ResultDto<ProductSeo> UrunKaydet(ProductSeo s, List<int> kategoriIdler, int? birincilId);
        ResultDto<object> B2bdenAktar();

        User? GirisKontrol(string eposta, string parola);
        bool KullaniciVar();
        ResultDto<User> KullaniciKaydet(User u, string? yeniParola);

        List<SecurityObject> GuvenlikNesneleri();
        List<RolePermission> RolYetkileri(int rolId);
        ResultDto<Role> RolKaydet(Role rol, List<RolePermission> yetkiler);
    }

    public class YonetimService(ShopDbContext db, B2bViewContext b2b, IKatalogService katalog, IIcerikService icerik,
                                Microsoft.Extensions.Configuration.IConfiguration config, B2bShop.Infrastructure.Service.OnbellekService.OnbellekAyari onbellek) : IYonetimService
    {
        private void Yenile() { katalog.Yenile(); icerik.Yenile(); }

        private static string HataMesaji(Exception ex)
        {
            var m = (ex.InnerException ?? ex).Message;
            if (m.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) || m.Contains("duplicate", StringComparison.OrdinalIgnoreCase))
                return "Bu değer (adres/slug ya da e-posta) başka bir kayıtta kullanılıyor.";
            if (m.Contains("REFERENCE", StringComparison.OrdinalIgnoreCase))
                return "Bu kayıt başka kayıtlarda kullanıldığı için silinemez.";
            return "Kayıt yapılamadı: " + m;
        }

        // ---------- Genel ----------
        public List<T> Liste<T>() where T : class => db.GetTable<T>().ToList();

        public T? Getir<T>(int id) where T : class => db.Bul<T>(id);

        public ResultDto<T> Kaydet<T>(T kayit, int id) where T : class
        {
            try
            {
                if (kayit is SeoAlanlari s)
                {
                    s.Slug = Slug.Olustur(s.Slug);
                    if (s.Slug.Length == 0) return new() { State = false, Message = "Adres (slug) boş olamaz." };
                    s.UpdatedDate = DateTime.Now;
                }
                // Sitede HTML olarak basılan alanlar temizlenir (XSS)
                switch (kayit)
                {
                    case ContentPage hp: hp.Content = IcerikTemizleyici.Html(hp.Content) ?? ""; break;
                    case Category hc: hc.Description = IcerikTemizleyici.Html(hc.Description); break;
                    case Brand hb: hb.Description = IcerikTemizleyici.Html(hb.Description); break;
                    case SiteSetting ss:
                        if (ss.CacheMinutes is < 1 or > 1440) return new() { State = false, Message = "Önbellek süresi 1 ile 1440 dakika arasında olmalı." };
                        ss.MapEmbed = IcerikTemizleyici.Harita(ss.MapEmbed, out var h1);
                        if (h1 != null) return new() { State = false, Message = h1 };
                        ss.OrganizationJsonLd = IcerikTemizleyici.JsonLd(ss.OrganizationJsonLd, out var h2);
                        if (h2 != null) return new() { State = false, Message = h2 };
                        break;
                }
                // Sayfa adresi kökte (/hakkimizda): sabit adreslerle ve ürün adresleriyle çakışmasın
                if (kayit is ContentPage cp && SlugHatasi(cp.Slug, sayfaId: id) is string sh) return new() { State = false, Message = sh };
                // Kategori: en fazla 2 kırılım
                if (kayit is Category k)
                {
                    if (k.ParentId == 0) k.ParentId = null;
                    if (k.ParentId != null)
                    {
                        if (k.ParentId == k.Id) return new() { State = false, Message = "Kategori kendisinin üst kategorisi olamaz." };
                        var ust = db.Categories.FirstOrDefault(x => x.Id == k.ParentId);
                        if (ust == null || ust.ParentId != null) return new() { State = false, Message = "Üst kategori bir ana kategori olmalı (en fazla 2 kırılım)." };
                        if (id > 0 && db.Categories.Any(x => x.ParentId == id)) return new() { State = false, Message = "Alt kategorisi olan bir kategori, başka bir kategorinin altına taşınamaz." };
                    }
                }
                // Adres değişirse eskisi 301 ile yenisine yönlenir
                var eskiUrl = id == 0 ? null : kayit switch
                {
                    Category => katalog.KategoriYonetim(id)?.Url,
                    Brand => katalog.MarkaYonetim(id)?.Url,
                    ContentPage => db.ContentPages.Where(x => x.Id == id).Select(x => "/" + x.Slug).FirstOrDefault(),
                    Catalog => db.Catalogs.Where(x => x.Id == id).Select(x => "/katalog/" + x.Slug).FirstOrDefault(),
                    _ => null
                };

                if (id == 0) db.Ekle(kayit); else db.Update(kayit);

                if (eskiUrl != null)
                {
                    var yeniUrl = kayit switch
                    {
                        Category c => c.ParentId is int p ? $"/kategori/{db.Categories.Where(x => x.Id == p).Select(x => x.Slug).First()}/{c.Slug}" : $"/kategori/{c.Slug}",
                        Brand b => "/marka/" + b.Slug,
                        ContentPage p => "/" + p.Slug,
                        Catalog c => "/katalog/" + c.Slug,
                        _ => null
                    };
                    EskiAdresYonlendir(eskiUrl, yeniUrl);
                    // Ana kategorinin adresi değiştiyse alt kategorilerin adresleri de değişir
                    if (kayit is Category ana && ana.ParentId == null)
                        foreach (var alt in katalog.KategoriYonetim(id)?.AltKategoriler ?? new())
                            EskiAdresYonlendir(alt.Url, $"/kategori/{ana.Slug}/{alt.Seo.Slug}");
                }
                if (kayit is SiteSetting ayar) onbellek.Dakika = ayar.CacheMinutes;
                Yenile();
                return new() { State = true, Message = "Kaydedildi.", Data = kayit };
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex);
                return new() { State = false, Message = HataMesaji(ex) };
            }
        }

        public ResultDto<T> Sil<T>(int id) where T : class
        {
            try
            {
                var k = db.Bul<T>(id);
                if (k == null) return new() { State = false, Message = "Kayıt bulunamadı." };
                switch (k)
                {
                    case User when db.Users.Count() <= 1:
                        return new() { State = false, Message = "Son kullanıcı silinemez." };
                    case Role when db.Users.Any(x => x.RoleId == id):
                        return new() { State = false, Message = "Bu gruba bağlı kullanıcılar var; önce kullanıcıları başka gruba alın." };
                    case Category c when c.B2bCategoryId != null:
                        return new() { State = false, Message = "b2b'den gelen kategori silinemez; pasif yapabilirsiniz." };
                    case Category when db.Categories.Any(x => x.ParentId == id):
                        return new() { State = false, Message = "Alt kategorisi olan kategori silinemez." };
                    case Brand b when b.B2bBrandId != null:
                        return new() { State = false, Message = "b2b'den gelen marka silinemez; pasif yapabilirsiniz." };
                }
                using (var tx = db.BeginTransaction())
                {
                    if (k is Category) db.ProductCategories.Where(x => x.CategoryId == id).Delete();
                    db.Delete(k);
                    tx.Commit();
                }
                Yenile();
                return new() { State = true, Message = "Silindi." };
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex);
                return new() { State = false, Message = HataMesaji(ex) };
            }
        }

        /// <summary>Kökteki adresler (sayfa ve ürün) için ayrılmış adlar ve çakışma kontrolü</summary>
        private static readonly HashSet<string> Ayrilmis = ["urunler", "markalar", "kataloglar", "iletisim", "bayi-basvurusu", "kategori", "marka",
            "katalog", "sayfa", "urun", "yonetim", "hata", "api", "guvenlik-kodu", "robots", "sitemap", "assets", "uploads", "favicon"];

        private string? SlugHatasi(string slug, int sayfaId = 0, int urunId = 0)
        {
            if (Ayrilmis.Contains(slug)) return $"\"{slug}\" sitenin sabit adreslerinden biri, başka bir adres seçin.";
            if (db.ContentPages.Any(x => x.Slug == slug && x.Id != sayfaId)) return "Bu adres bir sayfada kullanılıyor.";
            if (urunId == 0 && katalog.UrunBul(slug) is { } u && u.Seo.Slug == slug) return $"Bu adres bir üründe kullanılıyor ({u.Ad}).";
            if (urunId != 0 && db.ProductSeos.Any(x => x.Slug == slug && x.ProductId != urunId)) return "Bu adres başka bir üründe kullanılıyor.";
            return null;
        }

        // ---------- b2b aktarımı ----------
        public ResultDto<object> B2bdenAktar()
        {
            try
            {
                var kok = (config["B2b:ResimAdresi"] ?? "").TrimEnd('/');
                // Önce b2b'de silinmiş olanlar vitrinden kaldırılır, sonra mevcutlar güncellenir, en son yeniler aktarılır
                var (sk, sm) = B2bAktarim.SilinenleriTemizle(b2b, db);
                string? TamAdres(string? y) => string.IsNullOrWhiteSpace(y) ? null : y.StartsWith("http") ? y : kok + "/" + y.TrimStart('~', '/');
                var (gk, gm) = B2bAktarim.Guncelle(b2b, db, TamAdres);
                var (k, m) = B2bAktarim.Aktar(b2b, db, TamAdres);
                Yenile();
                var parcalar = new List<string>();
                if (k + m > 0) parcalar.Add($"{k} kategori, {m} marka aktarıldı");
                if (gk + gm > 0) parcalar.Add($"{gk} kategori, {gm} marka güncellendi");
                if (sk + sm > 0) parcalar.Add($"b2b'de silinmiş {sk} kategori, {sm} marka vitrinden kaldırıldı");
                return new() { State = true, Message = parcalar.Count == 0 ? "b2b'de yeni, değişen ya da silinmiş kategori/marka yok." : string.Join("; ", parcalar) + "." };
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex);
                return new() { State = false, Message = HataMesaji(ex) };
            }
        }

        // ---------- Ürün SEO ve kategorileri ----------
        public ProductSeo UrunSeo(int urunId)
        {
            var s = db.ProductSeos.FirstOrDefault(x => x.ProductId == urunId);
            if (s != null) return s;
            var u = katalog.UrunYonetim(urunId);
            return new ProductSeo { ProductId = urunId, Slug = u?.Seo.Slug ?? "", IsVisible = true };
        }

        public List<ProductCategory> UrunKategorileri(int urunId) =>
            db.ProductCategories.Where(x => x.ProductId == urunId).ToList();

        /// <summary>Slug değişirse eski adres 301 ile yenisine yönlendirilir (arama motoru değeri korunur)</summary>
        private void EskiAdresYonlendir(string? eskiUrl, string? yeniUrl)
        {
            if (string.IsNullOrEmpty(eskiUrl) || string.IsNullOrEmpty(yeniUrl) || eskiUrl == yeniUrl) return;
            db.UrlRedirects.Where(x => x.OldUrl == yeniUrl).Delete();       // döngü olmasın
            var y = db.UrlRedirects.FirstOrDefault(x => x.OldUrl == eskiUrl);
            if (y == null) db.Ekle(new UrlRedirect { OldUrl = eskiUrl, NewUrl = yeniUrl, StatusCode = 301 });
            else db.UrlRedirects.Where(x => x.Id == y.Id).Set(x => x.NewUrl, yeniUrl).Update();
            db.UrlRedirects.Where(x => x.NewUrl == eskiUrl).Set(x => x.NewUrl, yeniUrl).Update();   // zincirleri kısalt
        }

        public ResultDto<ProductSeo> UrunKaydet(ProductSeo s, List<int> kategoriIdler, int? birincilId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(s.Slug) && katalog.UrunYonetim(s.ProductId) is { } ua) s.Slug = Slug.IdIle(ua.Ad, ua.Id);   // boşsa varsayılan adres
                s.Slug = Slug.Olustur(s.Slug);
                if (s.Slug.Length == 0) return new() { State = false, Message = "Adres (slug) boş olamaz." };
                s.UpdatedDate = DateTime.Now;
                var u = katalog.UrunYonetim(s.ProductId);
                if (SlugHatasi(s.Slug, urunId: s.ProductId) is string sh) return new() { State = false, Message = sh };

                // Vitrin kategorileri: b2b'deki kategorisi her zaman dahildir; burada eklenenler ProductCategories'e yazılır
                using var tx = db.BeginTransaction();
                db.ProductCategories.Where(x => x.ProductId == s.ProductId).Delete();
                var sira = 0;
                foreach (var kid in kategoriIdler.Distinct())
                    db.Ekle(new ProductCategory { ProductId = s.ProductId, CategoryId = kid, IsPrimary = kid == birincilId, SortOrder = sira++ });
                if (birincilId is int b && !kategoriIdler.Contains(b))
                    db.Ekle(new ProductCategory { ProductId = s.ProductId, CategoryId = b, IsPrimary = true, SortOrder = sira });

                var mevcut = db.ProductSeos.FirstOrDefault(x => x.ProductId == s.ProductId);
                if (mevcut == null) { s.Id = 0; db.Ekle(s); } else { s.Id = mevcut.Id; db.Update(s); }
                EskiAdresYonlendir(u?.Url, "/" + s.Slug);
                tx.Commit();
                Yenile();
                return new() { State = true, Message = "Kaydedildi.", Data = s };
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex);
                return new() { State = false, Message = HataMesaji(ex) };
            }
        }

        // ---------- Kullanıcı ----------
        public bool KullaniciVar() => db.Users.Any();

        public User? GirisKontrol(string eposta, string parola)
        {
            var u = db.Users.FirstOrDefault(x => x.Email == eposta.Trim() && x.IsActive);
            if (u == null || !Parola.Dogrula(parola, u.PasswordHash)) return null;
            if (u.RoleId != null && !db.Roles.Any(r => r.RoleId == u.RoleId && r.IsActive)) return null;   // grubu pasif
            u.LastLoginDate = DateTime.Now;
            db.Users.Where(x => x.Id == u.Id).Set(x => x.LastLoginDate, u.LastLoginDate).Update();
            return u;
        }

        public ResultDto<User> KullaniciKaydet(User u, string? yeniParola)
        {
            if (string.IsNullOrWhiteSpace(u.FullName) || string.IsNullOrWhiteSpace(u.Email))
                return new() { State = false, Message = "Ad soyad ve e-posta zorunludur." };
            if (u.RoleId == null || !db.Roles.Any(r => r.RoleId == u.RoleId))
                return new() { State = false, Message = "Kullanıcı grubu seçin." };
            if (u.Id == 0 || !string.IsNullOrEmpty(yeniParola))
            {
                if (Parola.Kontrol(yeniParola) is string h) return new() { State = false, Message = h };
                u.PasswordHash = Parola.Ozetle(yeniParola!);
            }
            else u.PasswordHash = db.Users.Where(x => x.Id == u.Id).Select(x => x.PasswordHash).FirstOrDefault() ?? "";
            u.Email = u.Email.Trim();
            return Kaydet(u, u.Id);
        }

        // ---------- Roller ve yetkiler ----------
        public List<SecurityObject> GuvenlikNesneleri() => db.SecurityObjects.OrderBy(x => x.MainSecurityObjectId).ThenBy(x => x.Queno).ToList();

        public List<RolePermission> RolYetkileri(int rolId) => db.RolePermissions.Where(x => x.RoleId == rolId).ToList();

        public ResultDto<Role> RolKaydet(Role rol, List<RolePermission> yetkiler)
        {
            if (string.IsNullOrWhiteSpace(rol.RoleName)) return new() { State = false, Message = "Grup adı zorunludur." };
            try
            {
                using var tx = db.BeginTransaction();
                if (rol.RoleId == 0) db.Ekle(rol); else db.Update(rol);
                db.RolePermissions.Where(x => x.RoleId == rol.RoleId).Delete();
                var gecerli = db.SecurityObjects.Where(x => x.SeoUrl != null).Select(x => x.SecurityObjectId).ToHashSet();
                foreach (var y in yetkiler.Where(y => gecerli.Contains(y.SecurityObjectId) && (y.Selected || y.Inserted || y.Updated || y.Deleted)))
                {
                    y.RolePermissionId = 0; y.RoleId = rol.RoleId;
                    if (y.Inserted || y.Updated || y.Deleted) y.Selected = true;   // işlem yetkisi görüntülemeyi gerektirir
                    db.Ekle(y);
                }
                tx.Commit();
                return new() { State = true, Message = "Kaydedildi.", Data = rol };
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex);
                return new() { State = false, Message = HataMesaji(ex) };
            }
        }
    }
}
