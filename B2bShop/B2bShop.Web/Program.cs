using B2bShop.Dal.Context;
using B2bShop.Dal.Migrations;
using B2bShop.Infrastructure.Service.FormService;
using B2bShop.Infrastructure.Service.IcerikService;
using B2bShop.Infrastructure.Service.KatalogService;
using B2bShop.Web.Middleware;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.ResponseCompression;
using LinqToDB;
using LinqToDB.Extensions.DependencyInjection;
using LinqToDB.DataProvider.SqlServer;

var builder = WebApplication.CreateBuilder(args);

// Tüm ayarlar tek dosyada: appsettings.json (parola içerdiği için git'e girmez).
// Ortam değişkenleri (ConnectionStrings__ShopConnection vb.) dosyadaki değerin önüne geçer.
builder.Configuration.AddEnvironmentVariables();

B2bShop.Plugin.HataKaydi.Klasor = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Logs");

// Vitrin veritabanı (okuma/yazma) ve b2b veritabanı (yalnızca vwShop* view'leri, salt okunur)
builder.Services.AddLinqToDBContext<ShopDbContext>((sp, o) => o.UseSqlServer(builder.Configuration.GetConnectionString("ShopConnection")!, SqlServerVersion.v2017, SqlServerProvider.MicrosoftDataSqlClient).UseMappingSchema(ShopDbContext.Sema));
builder.Services.AddLinqToDBContext<B2bViewContext>((sp, o) => o.UseSqlServer(builder.Configuration.GetConnectionString("B2bConnection")!, SqlServerVersion.v2017, SqlServerProvider.MicrosoftDataSqlClient).UseMappingSchema(B2bViewContext.Sema));

builder.Services.AddShopMigration(builder.Configuration.GetConnectionString("ShopConnection")!);

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<B2bShop.Infrastructure.Service.OnbellekService.OnbellekAyari>();
builder.Services.AddSingleton<B2bShop.Infrastructure.Service.ResimKontrolService.IResimKontrolService>(new B2bShop.Infrastructure.Service.ResimKontrolService.ResimKontrolService(
    Path.Combine(builder.Environment.ContentRootPath, "App_Data", "resim-durum.json")));
builder.Services.AddSingleton<IKatalogService, KatalogService>();
builder.Services.AddScoped<IIcerikService, IcerikService>();
builder.Services.AddScoped<IFormService, FormService>();
builder.Services.AddScoped<B2bShop.Infrastructure.Service.BildirimService.IBildirimService, B2bShop.Infrastructure.Service.BildirimService.BildirimService>();
builder.Services.AddSingleton<B2bShop.Infrastructure.Service.BildirimService.MailParola>();
builder.Services.AddSingleton<B2bShop.Web.Services.GuvenlikKodu>();
builder.Services.AddScoped<B2bShop.Infrastructure.Service.YonetimService.IYonetimService, B2bShop.Infrastructure.Service.YonetimService.YonetimService>();
builder.Services.AddScoped<B2bShop.Infrastructure.Service.YetkiService.IYetkiService, B2bShop.Infrastructure.Service.YetkiService.YetkiService>();

// Yönetim paneli girişi (çerez). Anahtarlar App_Data/Keys altında saklanır; uygulama yeniden başlasa da oturum düşmez.
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Keys"))).SetApplicationName("B2bShop");
builder.Services.AddAuthentication("Yonetim").AddCookie("Yonetim", o =>
{
    o.LoginPath = "/yonetim/giris";
    o.AccessDeniedPath = "/yonetim/giris";
    o.ReturnUrlParameter = "donus";
    o.Cookie.Name = "KareVitrin_Yonetim";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;   // canlıda yalnızca HTTPS
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
});
builder.Services.AddAuthorization();

// SEO: küçük harfli adresler, sondaki / yok
builder.Services.AddRouting(o => { o.LowercaseUrls = true; o.AppendTrailingSlash = false; });
builder.Services.AddControllersWithViews();
builder.Services.AddResponseCompression(o => { o.EnableForHttps = true; o.Providers.Add<GzipCompressionProvider>(); o.Providers.Add<BrotliCompressionProvider>(); });

// Form gönderimi sınırı (IP başına 5 / 10 dk): spam engeli
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("giris", h => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        h.Connection.RemoteIpAddress?.ToString() ?? "?",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
    // Açık API'ler (arama önerisi, önizleme, güvenlik kodu): IP başına dakikada 120 istek
    o.AddPolicy("api", h => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        h.Connection.RemoteIpAddress?.ToString() ?? "?",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("form", h => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        h.Connection.RemoteIpAddress?.ToString() ?? "?",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
});

var app = builder.Build();

// Vitrin veritabanı şeması: bekleyen FluentMigrator migration'ları açılışta uygulanır (B2bShop.Dal/Migrations)
B2bShop.Dal.Migrations.VeritabaniKurulum.Uygula(app.Services, builder.Configuration.GetConnectionString("ShopConnection")!);

// Önbellek süresi Site Ayarları'ndan okunur
using (var kapsam = app.Services.CreateScope())
{
    try { var dk = kapsam.ServiceProvider.GetRequiredService<ShopDbContext>().SiteSettings.OrderBy(x => x.Id).Select(x => (int?)x.CacheMinutes).FirstOrDefault(); if (dk is int d) app.Services.GetRequiredService<B2bShop.Infrastructure.Service.OnbellekService.OnbellekAyari>().Dakika = d; }
    catch (Exception ex) { B2bShop.Plugin.HataKaydi.Yaz(ex, "Önbellek süresi okunamadı"); }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseResponseCompression();
// Güvenlik başlıkları: MIME koklama yok, site başka sitede çerçeveye alınamaz, yönlendiren bilgisi sınırlı, kamera/mikrofon/konum kapalı
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "SAMEORIGIN";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
    h["Content-Security-Policy"] = "frame-ancestors 'self'; base-uri 'self'; object-src 'none'; form-action 'self'";
    await next();
});
app.UseStatusCodePagesWithReExecute("/hata/{0}");
app.UseMiddleware<YonlendirmeMiddleware>();   // 404 olan eski adresler UrlRedirects tablosuna göre 301
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "public,max-age=604800"
});
// Dijital katalog sayfa resimleri büyük olduğu için wwwroot dışında tutulur (Katalog:Klasor); /assets/kataloglar altında sunulur
var katalogKlasor = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, app.Configuration["Katalog:Klasor"] ?? "../../assets/kataloglar"));
if (Directory.Exists(katalogKlasor))
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(katalogKlasor),
        RequestPath = "/assets/kataloglar",
        OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "public,max-age=2592000"
    });
app.UseRequestLocalization("tr-TR");   // ondalık sayılar (1,4142) ve tarihler Türkçe
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();   // tüm rotalar öznitelikle (SEO adresleri)

app.Run();
