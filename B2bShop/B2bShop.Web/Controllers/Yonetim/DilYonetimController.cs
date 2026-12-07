using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.Service.KatalogService;
using Microsoft.AspNetCore.Mvc;
using LinqToDB;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;

namespace B2bShop.Web.Controllers.Yonetim
{
    /// <summary>Diller, arayüz sözlüğü ve ürün/kategori/marka adı çevirileri (JSON uçları; sayfa dil-yonetimi.js ile çalışır)</summary>
    [Route("yonetim/dil")]
    public class DilYonetimController(ShopDbContext db, IKatalogService katalog, IMemoryCache cache) : YonetimTabanController
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private static string Norm(string? s) => string.Join(' ', (s ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        private void Temizle(string? lang = null)
        {
            cache.Remove(Controllers.DilController.DillerAnahtar);
            foreach (var l in db.Languages.Select(x => x.LanguageCode).ToList()) cache.Remove(Controllers.DilController.SozlukAnahtar(l));
            if (lang != null) cache.Remove(Controllers.DilController.SozlukAnahtar(lang));
        }

        [HttpGet("")]
        public IActionResult Index() => View("~/Views/Yonetim/Dil.cshtml");

        // ---- Diller ----
        [HttpGet("diller")]
        public IActionResult Diller() => Json(db.Languages.OrderBy(x => x.Queno).ToList().Select(x => new { kod = x.LanguageCode, ad = x.LanguageName, aktif = x.IsActive, sira = x.Queno }));

        public record DilIstek(string Kod, string Ad, bool Aktif, int Sira);
        [HttpPost("kaydet-dil"), ValidateAntiForgeryToken]
        public IActionResult KaydetDil([FromBody] DilIstek d)
        {
            var kod = (d.Kod ?? "").Trim().ToLowerInvariant();
            if (!System.Text.RegularExpressions.Regex.IsMatch(kod, "^[a-z]{2,3}(-[a-z0-9]{2,4})?$")) return Json(new { state = false, message = "Dil kodu 2-3 harf olmalı (ör. en, de, ar)." });
            if (string.IsNullOrWhiteSpace(d.Ad)) return Json(new { state = false, message = "Dil adı zorunlu." });
            var l = new Language { LanguageCode = kod, LanguageName = d.Ad.Trim(), Queno = d.Sira, IsActive = kod == "tr" || d.Aktif };   // kaynak dil kapatılamaz
            db.InsertOrReplace(l); Temizle();
            return Json(new { state = true, message = "Kaydedildi." });
        }

        [HttpPost("sil/dil"), ValidateAntiForgeryToken]
        public IActionResult SilDil(string kod)
        {
            kod = (kod ?? "").ToLowerInvariant();
            if (kod == "tr") return Json(new { state = false, message = "Kaynak dil silinemez." });
            db.UiTranslations.Where(x => x.LanguageCode == kod).Delete();
            db.ProductTranslations.Where(x => x.LanguageCode == kod).Delete();
            db.CategoryTranslations.Where(x => x.LanguageCode == kod).Delete();
            db.BrandTranslations.Where(x => x.LanguageCode == kod).Delete();
            db.Languages.Where(x => x.LanguageCode == kod).Delete();
            Temizle(kod);
            return Json(new { state = true, message = "Dil ve çevirileri silindi." });
        }

        // ---- Arayüz sözlüğü ----
        [HttpGet("ui")]
        public IActionResult Ui(string lang) => Json(db.UiTranslations.Where(x => x.LanguageCode == lang).OrderBy(x => x.SourceText).ToList().Select(x => new { id = x.UiTranslationId, kaynak = x.SourceText, hedef = x.TargetText }));

        public record UiIstek(string Lang, string Source, string? Target);
        [HttpPost("kaydet-ui"), ValidateAntiForgeryToken]
        public IActionResult KaydetUi([FromBody] UiIstek i)
        {
            var kaynak = Norm(i.Source);
            if (kaynak.Length == 0 || kaynak.Length > 400 || !db.Languages.Any(x => x.LanguageCode == i.Lang)) return Json(new { state = false, message = "Geçersiz kayıt." });
            var k = db.UiTranslations.FirstOrDefault(x => x.LanguageCode == i.Lang && x.SourceText == kaynak);
            var hedef = string.IsNullOrWhiteSpace(i.Target) ? null : i.Target.Trim();
            if (k == null) db.Ekle(new UiTranslation { LanguageCode = i.Lang, SourceText = kaynak, TargetText = hedef });
            else db.UiTranslations.Where(x => x.UiTranslationId == k.UiTranslationId).Set(x => x.TargetText, hedef).Update();
            Temizle(i.Lang);
            return Json(new { state = true, message = "Kaydedildi." });
        }

        [HttpPost("sil/ui"), ValidateAntiForgeryToken]
        public IActionResult SilUi(int id)
        {
            var l = db.UiTranslations.Where(x => x.UiTranslationId == id).Select(x => x.LanguageCode).FirstOrDefault();
            db.UiTranslations.Where(x => x.UiTranslationId == id).Delete(); Temizle(l);
            return Json(new { state = true, message = "Silindi." });
        }

        // ---- Ürün / kategori / marka adları ----
        [HttpGet("icerik")]
        public IActionResult Icerik(string lang, string tur, string? ara, int al = 200)
        {
            al = Math.Clamp(al, 1, 500);
            var q = (ara ?? "").Trim().ToLower(Tr);
            bool Esles(string? a, string? b = null) => q.Length == 0 || (a ?? "").ToLower(Tr).Contains(q) || (b ?? "").ToLower(Tr).Contains(q);
            switch (tur)
            {
                case "urun":
                    var uc = db.ProductTranslations.Where(x => x.LanguageCode == lang).ToDictionary(x => x.ProductId, x => x.ProductName);
                    return Json(katalog.TumUrunler().Concat(katalog.GizliUrunler()).Where(u => Esles(u.Ad, u.Kod)).Take(al)
                        .Select(u => new { id = u.Id, kaynak = u.Ad, kod = u.Kod, ad = uc.GetValueOrDefault(u.Id) }));
                case "kategori":
                    var kc = db.CategoryTranslations.Where(x => x.LanguageCode == lang).ToDictionary(x => x.CategoryId, x => x.CategoryName);
                    return Json(db.Categories.OrderBy(x => x.Name).ToList().Where(c => Esles(c.Name)).Take(al).Select(c => new { id = c.Id, kaynak = c.Name, kod = (string?)null, ad = kc.GetValueOrDefault(c.Id) }));
                case "marka":
                    var mc = db.BrandTranslations.Where(x => x.LanguageCode == lang).ToDictionary(x => x.BrandId, x => x.BrandName);
                    return Json(db.Brands.OrderBy(x => x.Name).ToList().Where(b => Esles(b.Name)).Take(al).Select(b => new { id = b.Id, kaynak = b.Name, kod = (string?)null, ad = mc.GetValueOrDefault(b.Id) }));
            }
            return BadRequest();
        }

        public record IcerikIstek(string Lang, string Tur, int Id, string? Ad);
        [HttpPost("kaydet-icerik"), ValidateAntiForgeryToken]
        public IActionResult KaydetIcerik([FromBody] IcerikIstek i)
        {
            if (!db.Languages.Any(x => x.LanguageCode == i.Lang)) return Json(new { state = false, message = "Dil bulunamadı." });
            var ad = string.IsNullOrWhiteSpace(i.Ad) ? null : i.Ad.Trim();
            if (ad != null && ad.Length > 400) return Json(new { state = false, message = "En fazla 400 karakter." });
            switch (i.Tur)
            {
                case "urun": db.InsertOrReplace(new ProductTranslation { LanguageCode = i.Lang, ProductId = i.Id, ProductName = ad }); break;
                case "kategori": db.InsertOrReplace(new CategoryTranslation { LanguageCode = i.Lang, CategoryId = i.Id, CategoryName = ad }); break;
                case "marka": db.InsertOrReplace(new BrandTranslation { LanguageCode = i.Lang, BrandId = i.Id, BrandName = ad }); break;
                default: return BadRequest();
            }
            Temizle(i.Lang);
            return Json(new { state = true, message = "Kaydedildi." });
        }

        // ---- Sayfa içerikleri ----
        [HttpGet("sayfalar")]
        public IActionResult Sayfalar(string lang)
        {
            var c = db.PageTranslations.Where(x => x.LanguageCode == lang).ToDictionary(x => x.PageId);
            return Json(db.ContentPages.OrderBy(x => x.SortOrder).ToList().Select(p => new { id = p.Id, baslik = p.Title, ceviri = c.TryGetValue(p.Id, out var t) ? t.Title : null, cevrildi = c.ContainsKey(p.Id) && !string.IsNullOrWhiteSpace(c[p.Id].Content) }));
        }

        [HttpGet("sayfa")]
        public IActionResult Sayfa(string lang, int id)
        {
            var p = db.ContentPages.FirstOrDefault(x => x.Id == id);
            if (p == null) return NotFound();
            var t = db.PageTranslations.FirstOrDefault(x => x.LanguageCode == lang && x.PageId == id);
            return Json(new { kaynakBaslik = p.Title, kaynakIcerik = p.Content, kaynakMetaBaslik = p.MetaTitle, kaynakMetaAciklama = p.MetaDescription, baslik = t?.Title, icerik = t?.Content, metaBaslik = t?.MetaTitle, metaAciklama = t?.MetaDescription });
        }

        public record SayfaIstek(string Lang, int Id, string? Baslik, string? Icerik, string? MetaBaslik, string? MetaAciklama);
        [HttpPost("kaydet-sayfa"), ValidateAntiForgeryToken]
        public IActionResult KaydetSayfa([FromBody] SayfaIstek i)
        {
            if (!db.Languages.Any(x => x.LanguageCode == i.Lang) || !db.ContentPages.Any(x => x.Id == i.Id)) return Json(new { state = false, message = "Dil ya da sayfa bulunamadı." });
            string? B(string? s, int max) { s = string.IsNullOrWhiteSpace(s) ? null : s.Trim(); return s != null && s.Length > max ? s[..max] : s; }
            var t = db.PageTranslations.FirstOrDefault(x => x.LanguageCode == i.Lang && x.PageId == i.Id);
            var bos = string.IsNullOrWhiteSpace(i.Baslik) && string.IsNullOrWhiteSpace(i.Icerik) && string.IsNullOrWhiteSpace(i.MetaBaslik) && string.IsNullOrWhiteSpace(i.MetaAciklama);
            if (bos) { if (t != null) db.Delete(t); }
            else
            {
                t ??= new PageTranslation { LanguageCode = i.Lang, PageId = i.Id };
                t.Title = B(i.Baslik, 300); t.MetaTitle = B(i.MetaBaslik, 300); t.MetaDescription = B(i.MetaAciklama, 500);
                t.Content = string.IsNullOrWhiteSpace(i.Icerik) ? null : B2bShop.Infrastructure.Service.YonetimService.IcerikTemizleyici.Html(i.Icerik);
                db.InsertOrReplace(t);
            }
            Temizle(i.Lang);
            return Json(new { state = true, message = bos ? "Çeviri kaldırıldı (Türkçe gösterilecek)." : "Kaydedildi." });
        }
    }
}
