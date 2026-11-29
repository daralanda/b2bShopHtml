using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.ResponseDto;
using B2bShop.Infrastructure.Service.KatalogService;
using B2bShop.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace B2bShop.Web.Controllers.Yonetim
{
    /// <summary>
    /// b2b'den gelen ürünlerin vitrin ayarları: SEO alanları, görünürlük, kısa açıklama
    /// ve ürünün birden fazla kategoride gösterilmesi. b2b verisi burada değiştirilmez.
    /// </summary>
    [Route("yonetim")]
    public class KatalogSeoYonetimController(IKatalogService katalog) : YonetimTabanController
    {
        // ---------- Ürünler ----------
        [HttpGet("urun")]
        public IActionResult Urunler() => View("~/Views/Yonetim/Urunler.cshtml");

        /// <summary>DataTables verisi: tüm ürünler (gizlenenler dahil), istemci tarafında sayfalanır/aranır</summary>
        [HttpGet("urun/veri")]
        public IActionResult UrunVeri() => Json(new
        {
            data = katalog.TumUrunler().Concat(katalog.GizliUrunler()).Select(u => new
            {
                u.Id, u.Ad, u.Kod, u.Url, u.Yeni, u.Gizli,
                Gorsel = u.Gorsel ?? "/assets/images/urun-yok.svg",
                Marka = u.Marka?.Ad ?? "",
                Kategori = u.AnaKategori?.Ad ?? "",
                KategoriSayisi = u.KategoriIdler.Count,
                Meta = !string.IsNullOrWhiteSpace(u.Seo.MetaDescription) || !string.IsNullOrWhiteSpace(u.KisaAciklama),
                GorselVar = u.Gorseller.Count > 0
            })
        });

        [HttpGet("urun/{id:int}")]
        public IActionResult Urun(int id)
        {
            var u = katalog.UrunYonetim(id);
            if (u == null) return NotFound();
            var m = SeoModel("Ürün: " + u.Ad, "/yonetim/urun", $"/yonetim/urun/{id}", Servis.UrunSeo(id), u.Url,
                [new("ShortDescription", "Kısa açıklama (meta açıklama yoksa kullanılır)", "uzun", Genislik: 12),
                 new("IsNew", "Yeni ürün", "bool", Genislik: 3), new("IsVisible", "Vitrinde göster", "bool", Genislik: 3)]);
            ViewData["Urun"] = u;
            ViewData["Kategoriler"] = katalog.AnaKategoriler();
            ViewData["Secili"] = Servis.UrunKategorileri(id);
            return FormSayfasi("~/Views/Yonetim/_UrunForm.cshtml", m);
        }

        [HttpPost("urun/{id:int}"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Urun(int id, IFormCollection _, List<int>? kategoriler, int? birincil)
        {
            if (katalog.UrunYonetim(id) == null) return NotFound();
            var s = Servis.UrunSeo(id);
            await Bagla(s, "Slug", "H1", "MetaTitle", "MetaDescription", "Canonical", "OgImageUrl", "ShortDescription");
            s.NoIndex = Request.Form["NoIndex"].Contains("true"); s.IsVisible = Request.Form["IsVisible"].Contains("true"); s.IsNew = Request.Form["IsNew"].Contains("true");
            s.ProductId = id;
            var r = Servis.UrunKaydet(s, kategoriler ?? new(), birincil);
            return Sonuc(r.State, r.Message, "/yonetim/urun");
        }

        // ---------- yardımcılar ----------
        private CrudModel SeoModel(string baslik, string liste, string rota, object kayit, string onizle, Alan[] ekAlanlar) => new()
        {
            Baslik = baslik, Rota = liste, Kayit = kayit, Id = 1, OnizleUrl = onizle, SilVar = false, Kaydet = Yetki?.Duzenle ?? true,
            Alanlar = [.. ekAlanlar, .. Alan.SeoAlanlari()],
            Mesaj = TempData["Mesaj"] as string, Basarili = TempData["Basarili"] as bool? ?? false
        };
    }
}
