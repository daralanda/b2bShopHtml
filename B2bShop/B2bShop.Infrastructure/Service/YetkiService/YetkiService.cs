using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace B2bShop.Infrastructure.Service.YetkiService
{
    public enum Islem { Goruntule, Ekle, Duzenle, Sil }

    /// <summary>Bir rolün bir ekrandaki yetkisi (SecurityObject + RolePermission)</summary>
    public record EkranYetkisi(SecurityObject Ekran, bool Goruntule, bool Ekle, bool Duzenle, bool Sil)
    {
        public bool Var(Islem i) => i switch { Islem.Ekle => Ekle, Islem.Duzenle => Duzenle, Islem.Sil => Sil, _ => Goruntule };
    }

    public interface IYetkiService
    {
        /// <summary>Adrese karşılık gelen ekran (SeoUrl en uzun eşleşen); yoksa null</summary>
        SecurityObject? Ekran(string yol);
        EkranYetkisi? Yetki(int? rolId, string yol);
        /// <summary>Menü: rolün görebildiği ekranlar, gruplarıyla</summary>
        List<(SecurityObject Grup, List<SecurityObject> Ekranlar)> Menu(int? rolId);
        /// <summary>Kullanıcının güncel rolü (çerezde değil veritabanında; rol değişikliği hemen geçerli olur). Pasif kullanıcıda null.</summary>
        int? KullaniciRolu(int kullaniciId);
        void Yenile();
    }

    /// <summary>b2b'deki gibi: Roles → RolePermissions → SecurityObjects. Sonuçlar 5 dk önbellekte, rol kaydedilince yenilenir.</summary>
    public class YetkiService(ShopDbContext db, IMemoryCache cache) : IYetkiService
    {
        private const string On = "yetki:";

        private List<SecurityObject> Ekranlar() => cache.GetOrCreate(On + "ekran", e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return db.SecurityObjects.AsNoTracking().OrderBy(x => x.MainSecurityObjectId).ThenBy(x => x.Queno).ToList();
        })!;

        private Dictionary<int, RolePermission> Izinler(int rolId) => cache.GetOrCreate(On + "rol:" + rolId, e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var aktif = db.Roles.AsNoTracking().Any(r => r.RoleId == rolId && r.IsActive);
            return aktif ? db.RolePermissions.AsNoTracking().Where(x => x.RoleId == rolId).ToDictionary(x => x.SecurityObjectId) : new();
        })!;

        public SecurityObject? Ekran(string yol)
        {
            yol = yol.TrimEnd('/').ToLowerInvariant();
            return Ekranlar().Where(x => !string.IsNullOrEmpty(x.SeoUrl) && (yol == x.SeoUrl || yol.StartsWith(x.SeoUrl + "/")))
                .OrderByDescending(x => x.SeoUrl!.Length).FirstOrDefault();
        }

        public EkranYetkisi? Yetki(int? rolId, string yol)
        {
            var ekran = Ekran(yol);
            if (ekran == null) return null;
            if (rolId is not int r || !Izinler(r).TryGetValue(ekran.SecurityObjectId, out var p)) return new(ekran, false, false, false, false);
            return new(ekran, p.Selected, p.Inserted, p.Updated, p.Deleted);
        }

        public List<(SecurityObject Grup, List<SecurityObject> Ekranlar)> Menu(int? rolId)
        {
            var izin = rolId is int r ? Izinler(r) : new();
            var tum = Ekranlar();
            return tum.Where(x => x.MainSecurityObjectId == 0).OrderBy(x => x.Queno)
                .Select(g => (g, tum.Where(x => x.MainSecurityObjectId == g.SecurityObjectId && x.IsMenu && x.SeoUrl != null
                                               && izin.TryGetValue(x.SecurityObjectId, out var p) && p.Selected).OrderBy(x => x.Queno).ToList()))
                .Where(x => x.Item2.Count > 0).ToList();
        }

        public int? KullaniciRolu(int kullaniciId) => cache.GetOrCreate(On + "kullanici:" + kullaniciId, e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            return db.Users.AsNoTracking().Where(x => x.Id == kullaniciId && x.IsActive).Select(x => x.RoleId).FirstOrDefault();
        });

        public void Yenile()
        {
            foreach (var id in db.Users.AsNoTracking().Select(x => x.Id).ToList()) cache.Remove(On + "kullanici:" + id);
            cache.Remove(On + "ekran");
            foreach (var id in db.Roles.AsNoTracking().Select(x => x.RoleId).ToList()) cache.Remove(On + "rol:" + id);
        }
    }
}
