using B2bShop.Dal.Context;
using B2bShop.Infrastructure.Service.FormService;
using B2bShop.Infrastructure.Service.IcerikService;
using B2bShop.Infrastructure.Service.KatalogService;
using B2bShop.Web.Middleware;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Gizli ayarlar (bağlantı cümleleri) depoda tutulmaz: appsettings.Local.json (git'e girmez) ya da ortam değişkenleri
// (ConnectionStrings__ShopConnection, ConnectionStrings__B2bConnection). Ortam değişkeni önceliklidir.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);
builder.Configuration.AddEnvironmentVariables();

B2bShop.Plugin.HataKaydi.Klasor = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Logs");

// Vitrin veritabanı (okuma/yazma) ve b2b veritabanı (yalnızca vwShop* view'leri, salt okunur)
builder.Services.AddDbContext<ShopDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("ShopConnection")));
builder.Services.AddDbContext<B2bViewContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("B2bConnection")));

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<B2bShop.Infrastructure.Service.ResimKontrolService.IResimKontrolService>(new B2bShop.Infrastructure.Service.ResimKontrolService.ResimKontrolService(
    Path.Combine(builder.Environment.ContentRootPath, "App_Data", "resim-durum.json")));
builder.Services.AddSingleton<IKatalogService, KatalogService>();
builder.Services.AddScoped<IIcerikService, IcerikService>();
builder.Services.AddScoped<IFormService, FormService>();
builder.Services.AddScoped<B2bShop.Infrastructure.Service.BildirimService.IBildirimService, B2bShop.Infrastructure.Service.BildirimService.BildirimService>();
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
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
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
    o.AddPolicy("form", h => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        h.Connection.RemoteIpAddress?.ToString() ?? "?",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseResponseCompression();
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
