using B2bShop.Infrastructure.Service.YetkiService;
using B2bShop.Infrastructure.Service.YonetimService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace B2bShop.Web.Controllers.Yonetim
{
    /// <summary>
    /// Yönetim paneli tabanı: giriş zorunlu, arama motoruna kapalı.
    /// Yetki (b2b'deki gibi): adres → SecurityObjects.SeoUrl → kullanıcının rolündeki RolePermissions.
    ///   GET = görüntüleme · POST .../duzenle (yeni) = ekleme · POST .../duzenle/{id} ve diğer POST'lar = düzenleme · POST .../sil = silme
    /// Hiçbir ekrana bağlı olmayan adresler (pano) her giriş yapmış kullanıcıya açıktır.
    /// </summary>
    [Authorize(AuthenticationSchemes = "Yonetim")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public abstract class YonetimTabanController : Controller
    {
        protected IYonetimService Servis => HttpContext.RequestServices.GetRequiredService<IYonetimService>();
        protected IYetkiService YetkiServis => HttpContext.RequestServices.GetRequiredService<IYetkiService>();
        protected int? RolId => int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var u) ? YetkiServis.KullaniciRolu(u) : null;
        /// <summary>Bu ekrandaki yetkiler (görünümde Yeni/Sil düğmeleri buna göre)</summary>
        protected EkranYetkisi? Yetki { get; private set; }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            var yol = Request.Path.Value ?? "";
            Yetki = YetkiServis.Yetki(RolId, yol);
            ViewData["Yetki"] = Yetki;
            if (Yetki != null)
            {
                var islem = Islem.Goruntule;
                if (HttpMethods.IsPost(Request.Method))
                {
                    var alt = yol[Yetki.Ekran.SeoUrl!.Length..].ToLowerInvariant();
                    islem = alt.StartsWith("/sil") ? Islem.Sil
                          : alt.StartsWith("/duzenle") && !System.Text.RegularExpressions.Regex.IsMatch(alt, @"^/duzenle/[1-9]") ? Islem.Ekle
                          : alt.Length == 0 && Yetki.Ekran.MainSecurityObjectId == 5 && Yetki.Ekran.IsMenu == false ? Islem.Goruntule   // yükleme/önbellek gibi işlem ekranları
                          : Islem.Duzenle;
                }
                if (!Yetki.Var(islem))
                {
                    context.Result = Ajax
                        ? new JsonResult(new { state = false, message = $"\"{Yetki.Ekran.ObjectDisplayName}\" ekranında bu işlem için yetkiniz yok." }) { StatusCode = 403 }
                        : new ViewResult { ViewName = "~/Views/Yonetim/Yetkisiz.cshtml", ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<string>(ViewData, Yetki.Ekran.ObjectDisplayName), StatusCode = 403 };
                    return;
                }
            }
            base.OnActionExecuting(context);
        }

        /// <summary>Formdan yalnızca adı verilen alanları modele aktarır (fazladan alan gönderilerek değer değiştirilemez)</summary>
        protected Task<bool> Bagla<T>(T model, params string[] alanlar) where T : class =>
            TryUpdateModelAsync(model, "", m => m.PropertyName != null && alanlar.Contains(m.PropertyName));

        protected void Bildir(string mesaj, bool basarili) { TempData["Mesaj"] = mesaj; TempData["Basarili"] = basarili; }

        /// <summary>Modal / fetch isteği mi (yonetim.js X-Requested-With gönderir)</summary>
        protected bool Ajax => Request.Headers.XRequestedWith == "XMLHttpRequest";

        /// <summary>İşlem sonucu: modaldan geldiyse JSON, değilse mesajla yönlendirme</summary>
        protected IActionResult Sonuc(bool state, string message, string donus)
        {
            if (Ajax) return Json(new { state, message });
            Bildir(message, state);
            return Redirect(donus);
        }

        /// <summary>Modalda açılacak form: Ajax ise yalnızca form (partial), değilse tam sayfa</summary>
        protected IActionResult FormSayfasi(string partial, object model) =>
            Ajax ? PartialView(partial, model) : View("~/Views/Yonetim/TamSayfa.cshtml", (partial, model));
    }

    /// <summary>
    /// Id'li tablolar için genel liste / ekle / düzenle / sil ekranı. Alt sınıf yalnızca alanları ve başlığı tanımlar;
    /// form, Alanlar listesine göre tek bir görünümden (Views/Yonetim/Form.cshtml) üretilir.
    /// </summary>
    public abstract class CrudController<T> : YonetimTabanController where T : class, new()
    {
        protected abstract string Baslik { get; }
        protected abstract string Rota { get; }
        protected abstract Alan[] Alanlar { get; }
        protected abstract string[] ListeKolonlari { get; }
        protected virtual bool Ekle => true;
        protected virtual bool SilVar => true;
        protected virtual IEnumerable<T> Sirala(IEnumerable<T> l) => l.OrderByDescending(x => CrudModel.Deger(x, "Id"));
        protected virtual string? OnizleUrl(T kayit) => null;
        protected virtual T YeniKayit() => new();
        /// <summary>Liste başlığındaki ek düğmeler (ör. "b2b'den aktar")</summary>
        protected virtual (string Metin, string Url, string Ikon)[] EkIslemler => [];

        protected CrudModel Model(T? kayit = null, int id = 0) => new()
        {
            Baslik = Baslik, Rota = Rota, Alanlar = Alanlar, ListeKolonlari = ListeKolonlari,
            Ekle = Ekle && (Yetki?.Ekle ?? true), SilVar = SilVar && (Yetki?.Sil ?? true),
            Kaydet = id == 0 ? (Yetki?.Ekle ?? true) : (Yetki?.Duzenle ?? true),
            EkIslemler = (Yetki?.Duzenle ?? true) ? EkIslemler : [],
            Kayit = kayit, Id = id, OnizleUrl = kayit != null && id > 0 ? OnizleUrl(kayit) : null,
            Mesaj = TempData["Mesaj"] as string, Basarili = TempData["Basarili"] as bool? ?? false
        };

        [HttpGet("")]
        public virtual IActionResult Index()
        {
            var m = Model();
            m.Kaydet = Yetki?.Duzenle ?? true;
            m.Kayitlar = Sirala(Servis.Liste<T>()).Cast<object>().ToList();
            return View("~/Views/Yonetim/Liste.cshtml", m);
        }

        [HttpGet("duzenle/{id:int?}")]
        public virtual IActionResult Duzenle(int id = 0)
        {
            if (id == 0 && !Ekle) return RedirectToAction("Index");
            var k = id == 0 ? YeniKayit() : Servis.Getir<T>(id);
            if (k == null) return NotFound();
            return FormSayfasi("~/Views/Yonetim/_Form.cshtml", Model(k, id));
        }

        [HttpPost("duzenle/{id:int?}"), ValidateAntiForgeryToken]
        public virtual async Task<IActionResult> Duzenle(int id, IFormCollection _)
        {
            if (id == 0 && !Ekle) return BadRequest();
            var k = id == 0 ? YeniKayit() : Servis.Getir<T>(id);
            if (k == null) return NotFound();
            var yazilabilir = Alanlar.Where(a => !a.SadeceOku).Select(a => a.Ad).ToArray();
            await Bagla(k, yazilabilir);
            // İşaretlenmemiş onay kutuları formda gelmez
            foreach (var a in Alanlar.Where(a => a.Tur == "bool" && !a.SadeceOku))
                typeof(T).GetProperty(a.Ad)!.SetValue(k, Request.Form[a.Ad].Contains("true"));
            KaydetmedenOnce(k);
            var r = Servis.Kaydet(k, id);
            if (Ajax) return Json(new { state = r.State, message = r.Message });
            if (!r.State)
            {
                var m = Model(k, id); m.Mesaj = r.Message; m.Basarili = false;
                return FormSayfasi("~/Views/Yonetim/_Form.cshtml", m);
            }
            Bildir(r.Message, true);
            return Redirect(Rota);
        }

        protected virtual void KaydetmedenOnce(T kayit) { }

        [HttpPost("sil/{id:int}"), ValidateAntiForgeryToken]
        public virtual IActionResult Sil(int id)
        {
            if (!SilVar) return BadRequest();
            var r = Servis.Sil<T>(id);
            return Sonuc(r.State, r.Message, Rota);
        }
    }
}
