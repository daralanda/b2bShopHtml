using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.Service.IcerikService;
using B2bShop.Infrastructure.Service.KatalogService;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers.Yonetim
{
    [Route("yonetim")]
    public class PanoYonetimController(IKatalogService katalog, IIcerikService icerik, IWebHostEnvironment env) : YonetimTabanController
    {
        [HttpGet("")]
        public IActionResult Index()
        {
            var urunler = katalog.TumUrunler();
            ViewData["Sayilar"] = new Dictionary<string, (int Sayi, string Url, string Ikon)>
            {
                ["Ürün"] = (urunler.Count, "/yonetim/urun", "bx-package"),
                ["Kategori"] = (katalog.AnaKategoriler().Sum(x => 1 + x.AltKategoriler.Count), "/yonetim/kategori", "bx-grid-alt"),
                ["Marka"] = (katalog.Markalar().Count, "/yonetim/marka", "bx-badge-check"),
                ["Okunmamış mesaj"] = (Servis.Liste<ContactMessage>().Count(x => !x.IsRead), "/yonetim/mesaj", "bx-envelope"),
                ["Yeni başvuru"] = (Servis.Liste<DealerApplication>().Count(x => x.Status == 0), "/yonetim/basvuru", "bx-user-plus"),
                ["Görselsiz ürün"] = (urunler.Count(x => x.Gorseller.Count == 0), "/yonetim/urun", "bx-image"),
                ["Açıklamasız ürün"] = (urunler.Count(x => string.IsNullOrWhiteSpace(x.Aciklama) && string.IsNullOrWhiteSpace(x.KisaAciklama)), "/yonetim/urun", "bx-text"),
            };
            return View("~/Views/Yonetim/Pano.cshtml");
        }

        /// <summary>b2b'de yapılan değişiklikler önbellek süresini beklemeden vitrine yansısın</summary>
        [HttpPost("onbellek"), ValidateAntiForgeryToken]
        public IActionResult Onbellek()
        {
            katalog.Yenile(); icerik.Yenile();
            Bildir("Vitrin verisi yenilendi.", true);
            return Redirect("/yonetim");
        }

        /// <summary>Görsel yükleme: wwwroot/uploads/yyyyMM/rastgele.uzanti — yalnızca resim, en fazla 5 MB</summary>
        [HttpPost("yukle"), ValidateAntiForgeryToken, RequestSizeLimit(5 * 1024 * 1024 + 4096)]
        public async Task<IActionResult> Yukle(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0) return BadRequest(new { hata = "Dosya seçilmedi." });
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (uzanti is not (".jpg" or ".jpeg" or ".png" or ".webp" or ".gif")) return BadRequest(new { hata = "Yalnızca jpg, png, webp, gif yüklenebilir." });
            if (dosya.Length > 5 * 1024 * 1024) return BadRequest(new { hata = "Dosya en fazla 5 MB olabilir." });

            // İçerik gerçekten resim mi (uzantı değiştirilmiş dosyaya karşı)
            var bas = new byte[12];
            using (var s = dosya.OpenReadStream()) { _ = await s.ReadAsync(bas); }
            bool Imza(params byte[] b) => bas.Take(b.Length).SequenceEqual(b);
            var resim = Imza(0xFF, 0xD8, 0xFF) || Imza(0x89, 0x50, 0x4E, 0x47) || Imza(0x47, 0x49, 0x46) ||
                        (Imza(0x52, 0x49, 0x46, 0x46) && bas[8] == 0x57 && bas[9] == 0x45);
            if (!resim) return BadRequest(new { hata = "Dosya geçerli bir resim değil." });

            var alt = DateTime.Now.ToString("yyyyMM");
            var klasor = Path.Combine(env.WebRootPath, "uploads", alt);
            Directory.CreateDirectory(klasor);
            var ad = Guid.NewGuid().ToString("N")[..16] + uzanti;
            await using (var f = System.IO.File.Create(Path.Combine(klasor, ad))) await dosya.CopyToAsync(f);
            return Json(new { url = $"/uploads/{alt}/{ad}" });
        }
    }
}
