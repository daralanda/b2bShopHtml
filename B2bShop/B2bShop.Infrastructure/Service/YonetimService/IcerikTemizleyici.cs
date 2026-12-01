using Ganss.Xss;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace B2bShop.Infrastructure.Service.YonetimService
{
    /// <summary>
    /// Panelden girilen ve sitede HTML olarak basılan içeriklerin temizlenmesi (kalıcı XSS'e karşı).
    /// Editör rolündeki bir kullanıcı da sayfa/kategori metnine script koyamaz; biçimlendirme (başlık, liste, tablo, bağlantı, resim) kalır.
    /// </summary>
    public static class IcerikTemizleyici
    {
        private static readonly HtmlSanitizer Temizleyici = Olustur();

        private static HtmlSanitizer Olustur()
        {
            var s = new HtmlSanitizer();
            s.AllowedSchemes.Clear();
            foreach (var sema in new[] { "http", "https", "mailto", "tel" }) s.AllowedSchemes.Add(sema);
            s.AllowedAttributes.Add("class");
            s.AllowDataAttributes = false;
            // Yeni sekmede açılan bağlantılar karşı sayfaya erişemesin
            s.PostProcessNode += (_, e) =>
            {
                if (e.Node is AngleSharp.Dom.IElement el && el.TagName == "A" && el.GetAttribute("target") == "_blank")
                    el.SetAttribute("rel", "noopener noreferrer");
            };
            return s;
        }

        /// <summary>HTML içerikten script, olay öznitelikleri (onclick...), javascript: bağlantıları, iframe/object/form vb. temizlenir</summary>
        public static string? Html(string? html) => string.IsNullOrWhiteSpace(html) ? html : Temizleyici.Sanitize(html);

        private static readonly Regex HaritaKaynagi = new(@"^https://(www\.)?google\.[a-z.]+/maps/embed\?[^""'<>\s]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Harita: yalnızca Google Maps "embed" iframe'i kabul edilir, güvenli bir iframe olarak yeniden üretilir</summary>
        public static string? Harita(string? girdi, out string? hata)
        {
            hata = null;
            if (string.IsNullOrWhiteSpace(girdi)) return null;
            var src = Regex.Match(girdi, @"src\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase).Groups[1].Value;
            if (src.Length == 0 && girdi.Trim().StartsWith("https://")) src = girdi.Trim();
            src = System.Net.WebUtility.HtmlDecode(src);
            if (!HaritaKaynagi.IsMatch(src)) { hata = "Harita için Google Maps → Paylaş → Harita yerleştir kodunu yapıştırın."; return null; }
            return $"<iframe src=\"{System.Net.WebUtility.HtmlEncode(src)}\" style=\"border:0\" allowfullscreen loading=\"lazy\" referrerpolicy=\"no-referrer-when-downgrade\" title=\"Harita\"></iframe>";
        }

        /// <summary>Ek JSON-LD: geçerli JSON olmalı; yeniden yazılarak script etiketinden taşma engellenir</summary>
        public static string? JsonLd(string? girdi, out string? hata)
        {
            hata = null;
            if (string.IsNullOrWhiteSpace(girdi)) return null;
            try
            {
                using var d = JsonDocument.Parse(girdi);
                return JsonSerializer.Serialize(d.RootElement, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Default });
            }
            catch (JsonException) { hata = "Ek JSON-LD geçerli bir JSON değil."; return null; }
        }
    }
}
