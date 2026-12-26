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

        // ---- b2b ürün açıklaması (b2b'deki Main.js → UrunAciklama ile aynı kurallar) ----
        private static readonly HashSet<string> IcerigiyleAtilan = new(StringComparer.OrdinalIgnoreCase)
        { "script", "style", "iframe", "object", "embed", "svg", "math", "template", "noscript", "form", "textarea", "select", "title" };

        private static readonly HtmlSanitizer UrunTemizleyici = UrunOlustur();

        private static HtmlSanitizer UrunOlustur()
        {
            var s = new HtmlSanitizer { KeepChildNodes = true, AllowDataAttributes = false };   // izinsiz etiket atılır, içindeki metin kalır
            void Yalniz(ISet<string> kume, string liste) { kume.Clear(); foreach (var x in liste.Split(' ')) kume.Add(x); }
            Yalniz(s.AllowedTags, "p br b strong i em u s sub sup h1 h2 h3 h4 h5 h6 ul ol li table thead tbody tfoot tr th td a span div blockquote hr img");
            Yalniz(s.AllowedAttributes, "href src alt colspan rowspan style");
            Yalniz(s.AllowedCssProperties, "text-align text-decoration text-decoration-line text-decoration-style text-decoration-color color background-color width");
            Yalniz(s.AllowedSchemes, "http https mailto tel");
            s.RemovingTag += (_, e) => { if (IcerigiyleAtilan.Contains(e.Tag.LocalName)) e.Tag.TextContent = ""; };
            s.PostProcessNode += (_, e) =>
            {
                if (e.Node is not AngleSharp.Dom.IElement el) return;
                if (el.LocalName == "a" && el.HasAttribute("href")) { el.SetAttribute("target", "_blank"); el.SetAttribute("rel", "noopener noreferrer"); }
                if (el.LocalName == "img") { if (el.HasAttribute("src")) el.SetAttribute("loading", "lazy"); else el.Remove(); }
            };
            return s;
        }

        /// <summary>
        /// b2b ürün açıklamasını gösterilecek güvenli HTML'e çevirir. Düz metinde boş satır paragraf, satır sonu br olur;
        /// b2b editöründe yazılmış HTML izinli etiketlerle temizlenir. "/uploads/..." gibi adresler b2b sitesine bağlanır.
        /// </summary>
        public static string UrunAciklama(string? metin, string? b2bAdres)
        {
            metin = metin?.Trim();
            if (string.IsNullOrEmpty(metin)) return "";
            if (!Regex.IsMatch(metin, "</?[a-z][^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                return string.Concat(Regex.Split(metin, @"\r?\n\s*\r?\n")
                    .Select(p => "<p>" + Regex.Replace(System.Net.WebUtility.HtmlEncode(p), @"\r?\n", "<br>") + "</p>"));
            return UrunTemizleyici.Sanitize(metin, (b2bAdres ?? "").TrimEnd('/'));
        }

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
