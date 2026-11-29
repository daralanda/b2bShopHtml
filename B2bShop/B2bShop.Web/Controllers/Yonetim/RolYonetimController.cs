using B2bShop.Dal.Entity;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers.Yonetim
{
    /// <summary>Kullanıcı grupları (Roles) ve ekran yetkileri (RolePermissions × SecurityObjects) — b2b'deki "Kullanıcı Grupları" ekranı</summary>
    [Route("yonetim/rol")]
    public class RolYonetimController : YonetimTabanController
    {
        [HttpGet("")]
        public IActionResult Index()
        {
            var roller = Servis.Liste<Role>().OrderBy(x => x.RoleId).ToList();
            var kullanicilar = Servis.Liste<User>();
            ViewData["KullaniciSayisi"] = roller.ToDictionary(r => r.RoleId, r => kullanicilar.Count(u => u.RoleId == r.RoleId));
            return View("~/Views/Yonetim/Roller.cshtml", roller);
        }

        [HttpGet("duzenle/{id:int?}")]
        public IActionResult Duzenle(int id = 0)
        {
            var rol = id == 0 ? new Role { IsActive = true } : Servis.Getir<Role>(id);
            if (rol == null) return NotFound();
            ViewData["Ekranlar"] = Servis.GuvenlikNesneleri();
            ViewData["Izinler"] = id == 0 ? new List<RolePermission>() : Servis.RolYetkileri(id);
            return FormSayfasi("~/Views/Yonetim/_RolForm.cshtml", rol);
        }

        [HttpPost("duzenle/{id:int?}"), ValidateAntiForgeryToken]
        public IActionResult Duzenle(int id, string RoleName, bool IsActive)
        {
            var rol = id == 0 ? new Role() : Servis.Getir<Role>(id);
            if (rol == null) return NotFound();
            rol.RoleName = (RoleName ?? "").Trim();
            rol.IsActive = IsActive;
            // Formdaki onay kutuları: y_{ekranId}_{s|i|u|d}
            var yetkiler = Servis.GuvenlikNesneleri().Where(x => x.SeoUrl != null).Select(e => new RolePermission
            {
                SecurityObjectId = e.SecurityObjectId,
                Selected = Request.Form.ContainsKey($"y_{e.SecurityObjectId}_s"),
                Inserted = Request.Form.ContainsKey($"y_{e.SecurityObjectId}_i"),
                Updated = Request.Form.ContainsKey($"y_{e.SecurityObjectId}_u"),
                Deleted = Request.Form.ContainsKey($"y_{e.SecurityObjectId}_d"),
            }).ToList();

            // Kendini kilitleme: kendi grubundan "Kullanıcı Grupları" yetkisini kaldıramaz / grubu pasif yapamaz
            if (id > 0 && id == RolId)
            {
                var rolEkrani = yetkiler.FirstOrDefault(x => x.SecurityObjectId == Yetki?.Ekran.SecurityObjectId);
                if (!rol.IsActive || rolEkrani == null || !rolEkrani.Updated)
                    return Sonuc(false, "Kendi grubunuzun Kullanıcı Grupları yetkisini kaldıramaz ya da grubu pasif yapamazsınız.", "/yonetim/rol");
            }
            var r = Servis.RolKaydet(rol, yetkiler);
            if (r.State) YetkiServis.Yenile();
            return Sonuc(r.State, r.Message, "/yonetim/rol");
        }

        [HttpPost("sil/{id:int}"), ValidateAntiForgeryToken]
        public IActionResult Sil(int id)
        {
            if (id == RolId) return Sonuc(false, "Kendi grubunuzu silemezsiniz.", "/yonetim/rol");
            var r = Servis.Sil<Role>(id);
            if (r.State) YetkiServis.Yenile();
            return Sonuc(r.State, r.Message, "/yonetim/rol");
        }
    }
}
