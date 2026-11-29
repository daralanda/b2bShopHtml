using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.Service.YonetimService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace B2bShop.Web.Controllers.Yonetim
{
    /// <summary>Yönetim girişi. Hiç kullanıcı yoksa ilk açılışta yönetici hesabı oluşturulur (kurulum).</summary>
    [Route("yonetim")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class HesapYonetimController(IYonetimService servis) : Controller
    {
        [HttpGet("giris")]
        public IActionResult Giris(string? donus)
        {
            Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            return View("~/Views/Yonetim/Giris.cshtml", new GirisModel { Donus = donus, Kurulum = !servis.KullaniciVar() });
        }

        [HttpPost("giris"), ValidateAntiForgeryToken, EnableRateLimiting("giris")]
        public async Task<IActionResult> Giris(GirisModel m)
        {
            m.Kurulum = !servis.KullaniciVar();
            User? u;
            if (m.Kurulum)
            {
                // İlk kurulum: girilen bilgilerle ilk yönetici oluşturulur
                var r = servis.KullaniciKaydet(new User { FullName = m.AdSoyad, Email = m.Eposta, IsActive = true, RoleId = servis.Liste<Role>().OrderBy(x => x.RoleId).Select(x => (int?)x.RoleId).FirstOrDefault() }, m.Parola);
                if (!r.State) { m.Hata = r.Message; m.Parola = ""; return View("~/Views/Yonetim/Giris.cshtml", m); }
                u = servis.GirisKontrol(m.Eposta, m.Parola);
            }
            else u = servis.GirisKontrol(m.Eposta ?? "", m.Parola ?? "");

            if (u == null)
            {
                m.Hata = "E-posta ya da parola hatalı."; m.Parola = "";
                return View("~/Views/Yonetim/Giris.cshtml", m);
            }
            var kimlik = new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
                new Claim(ClaimTypes.Name, u.FullName),
                new Claim(ClaimTypes.Email, u.Email)
            ], "Yonetim");
            await HttpContext.SignInAsync("Yonetim", new ClaimsPrincipal(kimlik));
            return LocalRedirect(Url.IsLocalUrl(m.Donus) ? m.Donus! : "/yonetim");
        }

        [HttpPost("cikis"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await HttpContext.SignOutAsync("Yonetim");
            return Redirect("/yonetim/giris");
        }
    }

    [Route("yonetim/kullanici")]
    public class KullaniciYonetimController : CrudController<User>
    {
        protected override string Baslik => "Kullanıcılar";
        protected override string Rota => "/yonetim/kullanici";
        protected override string[] ListeKolonlari => ["FullName", "Email", "RoleId", "IsActive", "LastLoginDate"];
        protected override Alan[] Alanlar =>
        [
            new("FullName", "Ad Soyad", Zorunlu: true), new("Email", "E-posta", "eposta", true),
            new("RoleId", "Kullanıcı grubu", "secim", true, Secenekler: [.. Servis.Liste<Role>().OrderBy(x => x.RoleName).Select(x => (x.RoleId.ToString(), x.RoleName + (x.IsActive ? "" : " (pasif)")))]),
            new("YeniParola", "Parola", "parola", Ipucu: "Yeni kullanıcıda zorunlu; düzenlemede boş bırakılırsa değişmez. En az 8 karakter, harf ve rakam."),
            new("IsActive", "Aktif", "bool"), new("LastLoginDate", "Son giriş", "tarih", SadeceOku: true),
        ];

        [HttpPost("duzenle/{id:int?}"), ValidateAntiForgeryToken]
        public override async Task<IActionResult> Duzenle(int id, IFormCollection _)
        {
            var k = id == 0 ? new User() : Servis.Getir<User>(id);
            if (k == null) return NotFound();
            await Bagla(k, nameof(Dal.Entity.User.FullName), nameof(Dal.Entity.User.Email), nameof(Dal.Entity.User.RoleId));
            k.IsActive = Request.Form["IsActive"].Contains("true");
            if (k.Id.ToString() == User.FindFirst(ClaimTypes.NameIdentifier)?.Value) k.IsActive = true;   // kendini pasif yapamaz
            var r = Servis.KullaniciKaydet(k, Request.Form["YeniParola"]);
            if (r.State) YetkiServis.Yenile();
            return Sonuc(r.State, r.Message, Rota);
        }
    }
}
