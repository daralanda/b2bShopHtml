using B2bShop.Infrastructure.Service.IcerikService;

namespace B2bShop.Web.Middleware
{
    /// <summary>
    /// SEO yönlendirmeleri (eski sitenin Google'daki adresleri kaybolmasın):
    ///  1) İstek UrlRedirects tablosunda varsa doğrudan hedefe 301 (zincir olmadan; sondaki "/" fark etmez).
    ///  2) Sonu "/" ile biten adres (eski WordPress düzeni) "/" olmadan aynı adrese 301.
    ///  3) Sayfa bulunamazsa (404) tablo yeniden denenir.
    /// Panel adresleri (/yonetim) ve statik dosyalar etkilenmez.
    /// </summary>
    public class YonlendirmeMiddleware(RequestDelegate next)
    {
        public async Task InvokeAsync(HttpContext ctx, IIcerikService icerik)
        {
            var yol = ctx.Request.Path.Value ?? "/";
            var getMi = HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method);
            if (getMi && yol.Length > 1 && !yol.StartsWith("/yonetim", StringComparison.OrdinalIgnoreCase))
            {
                var y = icerik.Yonlendirme(yol);
                if (y != null && !string.Equals(y.NewUrl.TrimEnd('/'), yol.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
                { Yonlendir(ctx, y.NewUrl, y.StatusCode == 302); return; }
                if (yol.EndsWith('/'))
                {
                    Yonlendir(ctx, yol.TrimEnd('/') + ctx.Request.QueryString, false);
                    return;
                }
            }

            await next(ctx);

            if (ctx.Response.StatusCode != 404 || ctx.Response.HasStarted || !getMi) return;
            var y2 = icerik.Yonlendirme(yol);
            if (y2 == null) return;
            ctx.Response.Clear();
            Yonlendir(ctx, y2.NewUrl, y2.StatusCode == 302);
        }

        private static void Yonlendir(HttpContext ctx, string hedef, bool gecici)
        {
            ctx.Response.StatusCode = gecici ? StatusCodes.Status302Found : StatusCodes.Status301MovedPermanently;
            ctx.Response.Headers.Location = hedef;
        }
    }
}
