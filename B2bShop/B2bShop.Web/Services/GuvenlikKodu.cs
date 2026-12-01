using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;

namespace B2bShop.Web.Services
{
    /// <summary>
    /// Form güvenlik kodu (captcha). Kod sunucuda üretilir, şifreli belirteç (10 dk geçerli) formda gizli alanda taşınır;
    /// görsel SVG olarak ayrı adresten gelir (sayfa kaynağında kod yazmaz). Her belirteç bir kez kullanılabilir.
    /// Dış servis (Google vb.) gerekmez.
    /// </summary>
    public class GuvenlikKodu(IDataProtectionProvider dp, IMemoryCache cache)
    {
        private const string Harfler = "ABCDEFGHJKLMNPRSTUVYZ23456789";   // karışan karakterler (0/O, 1/I) yok
        private readonly ITimeLimitedDataProtector _koruma = dp.CreateProtector("GuvenlikKodu").ToTimeLimitedDataProtector();

        /// <summary>Yeni kod üretir, formda saklanacak belirteci döner</summary>
        public string Yeni()
        {
            var kod = new string(Enumerable.Range(0, 5).Select(_ => Harfler[RandomNumberGenerator.GetInt32(Harfler.Length)]).ToArray());
            return _koruma.Protect(kod + "|" + Guid.NewGuid().ToString("N") + "|" + DateTime.UtcNow.Ticks, TimeSpan.FromMinutes(10));
        }

        private string? Coz(string? belirtec) => Parcala(belirtec)?.Kod;

        private (string Kod, DateTime Uretim)? Parcala(string? belirtec)
        {
            if (string.IsNullOrEmpty(belirtec)) return null;
            try
            {
                var p = _koruma.Unprotect(belirtec).Split('|');
                var zaman = p.Length > 2 && long.TryParse(p[2], out var t) ? new DateTime(t, DateTimeKind.Utc) : DateTime.MinValue;
                return (p[0], zaman);
            }
            catch { return null; }
        }

        /// <summary>Form, kod üretildikten bu süre geçmeden gönderilirse bot sayılır (insan formu bu kadar hızlı dolduramaz)</summary>
        private static readonly TimeSpan EnAzSure = TimeSpan.FromSeconds(3);

        /// <summary>Girilen kod doğru mu? Doğru da yanlış da olsa belirteç bir daha kullanılamaz.</summary>
        public bool Dogrula(string? belirtec, string? girilen)
        {
            var b = Parcala(belirtec);
            if (b == null || cache.TryGetValue("captcha:" + belirtec, out _)) return false;
            var kod = b.Value.Kod;
            if (DateTime.UtcNow - b.Value.Uretim < EnAzSure) return false;
            cache.Set("captcha:" + belirtec, true, TimeSpan.FromMinutes(11));
            return string.Equals(kod, (girilen ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Kodu bozulmuş SVG olarak çizer (karakterler döndürülmüş, gürültü çizgileri ve noktalar)</summary>
        public string? Svg(string? belirtec)
        {
            var kod = Coz(belirtec);
            if (kod == null) return null;
            int R(int a, int b) => RandomNumberGenerator.GetInt32(a, b);
            var sb = new StringBuilder("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"160\" height=\"50\" viewBox=\"0 0 160 50\">");
            sb.Append("<rect width=\"160\" height=\"50\" rx=\"6\" fill=\"#f4f5f8\"/>");
            for (var i = 0; i < 6; i++)
                sb.Append($"<path d=\"M{R(0, 40)} {R(5, 45)} Q{R(40, 120)} {R(0, 50)} {R(120, 160)} {R(5, 45)}\" stroke=\"#{R(0x70, 0xC0):x2}{R(0x70, 0xC0):x2}{R(0x70, 0xC0):x2}\" stroke-width=\"{R(1, 3)}\" fill=\"none\"/>");
            for (var i = 0; i < 30; i++)
                sb.Append($"<circle cx=\"{R(0, 160)}\" cy=\"{R(0, 50)}\" r=\"1\" fill=\"#9aa0ac\"/>");
            for (var i = 0; i < kod.Length; i++)
            {
                var x = 14 + i * 28 + R(-3, 4);
                var y = 34 + R(-5, 6);
                sb.Append($"<text x=\"{x}\" y=\"{y}\" transform=\"rotate({R(-25, 26)} {x} {y})\" font-family=\"Verdana,Arial,sans-serif\" font-size=\"{R(24, 31)}\" font-weight=\"bold\" fill=\"#{R(0x10, 0x60):x2}{R(0x10, 0x60):x2}{R(0x30, 0x70):x2}\">{kod[i]}</text>");
            }
            sb.Append("</svg>");
            return sb.ToString();
        }
    }
}
