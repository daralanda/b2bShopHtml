using B2bShop.Dal.View;
using Microsoft.EntityFrameworkCore;

namespace B2bShop.Dal.Context
{
    /// <summary>b2b veritabanı — yalnızca vwShop* view'leri, salt okunur (izleme kapalı)</summary>
    public class B2bViewContext : DbContext
    {
        public B2bViewContext(DbContextOptions<B2bViewContext> options) : base(options)
        {
            ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        }

        public DbSet<VwCategory> Categories => Set<VwCategory>();
        public DbSet<VwBrand> Brands => Set<VwBrand>();
        public DbSet<VwProduct> Products => Set<VwProduct>();
        public DbSet<VwProductImage> ProductImages => Set<VwProductImage>();
        public DbSet<VwExchange> Exchanges => Set<VwExchange>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<VwCategory>().HasKey(x => x.CategoryId);
            b.Entity<VwCategory>().ToView("vwShopCategories");
            b.Entity<VwBrand>().HasKey(x => x.BrandId);
            b.Entity<VwBrand>().ToView("vwShopBrands");
            b.Entity<VwProduct>().HasKey(x => x.ProductId);
            b.Entity<VwProduct>().ToView("vwShopProducts");
            b.Entity<VwProductImage>().HasKey(x => x.ProductImageId);
            b.Entity<VwProductImage>().ToView("vwShopProductImages");
            b.Entity<VwExchange>().HasKey(x => x.CurrencyCode);
            b.Entity<VwExchange>().ToView("vwShopExchanges");
            b.Entity<VwExchange>().Property(x => x.Buying).HasPrecision(18, 5);
            b.Entity<VwExchange>().Property(x => x.Selling).HasPrecision(18, 5);
        }

        // Yanlışlıkla yazma b2b'ye gitmesin
        public override int SaveChanges() => throw new InvalidOperationException("b2b veritabanı salt okunurdur.");
        public override Task<int> SaveChangesAsync(CancellationToken ct = default) => throw new InvalidOperationException("b2b veritabanı salt okunurdur.");
    }
}
