using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace B2bShop.Plugin
{
    /// <summary>SEO uyumlu URL parçası: "Akülü Matkap 18V" → "akulu-matkap-18v"</summary>
    public static class Slug
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        public static string Olustur(string? metin)
        {
            if (string.IsNullOrWhiteSpace(metin)) return "";
            var s = metin.Trim().ToLower(Tr)
                .Replace("ı", "i").Replace("ğ", "g").Replace("ü", "u").Replace("ş", "s").Replace("ö", "o").Replace("ç", "c");
            s = string.Concat(s.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
            s = Regex.Replace(s, "[^a-z0-9]+", "-").Trim('-');
            return s.Length > 120 ? s[..120].TrimEnd('-') : s;
        }

        /// <summary>SEO kaydı olmayan öğe için varsayılan slug: ad + "-" + id (her zaman benzersiz)</summary>
        public static string IdIle(string? ad, int id) => $"{Olustur(ad)}-{id}".TrimStart('-');

        /// <summary>"akulu-matkap-1234" → 1234</summary>
        public static int? SondakiId(string? slug)
        {
            var m = Regex.Match(slug ?? "", @"-(\d+)$");
            return m.Success && int.TryParse(m.Groups[1].Value, out var id) ? id : null;
        }

        /// <summary>"AKÜLÜ ELEKTRİKLİ" → "Akülü Elektrikli"</summary>
        public static string BaslikHarf(string? metin)
        {
            if (string.IsNullOrWhiteSpace(metin)) return "";
            return Regex.Replace(metin.Trim().ToLower(Tr), @"(^|[\s/(\-])(\S)", m => m.Groups[1].Value + m.Groups[2].Value.ToUpper(Tr));
        }
    }
}
