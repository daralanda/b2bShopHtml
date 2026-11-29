using B2bShop.Dal.Entity;
using Microsoft.EntityFrameworkCore;

namespace B2bShop.Dal.Context
{
    /// <summary>Vitrin veritabanı (dbKareShop) — okuma/yazma</summary>
    public class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
    {
        public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Brand> Brands => Set<Brand>();
        public DbSet<SocialLink> SocialLinks => Set<SocialLink>();
        public DbSet<MailSetting> MailSettings => Set<MailSetting>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<SecurityObject> SecurityObjects => Set<SecurityObject>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<ProductSeo> ProductSeos => Set<ProductSeo>();
        public DbSet<UrlRedirect> UrlRedirects => Set<UrlRedirect>();
        public DbSet<ContentPage> ContentPages => Set<ContentPage>();
        public DbSet<Catalog> Catalogs => Set<Catalog>();
        public DbSet<Slider> Sliders => Set<Slider>();
        public DbSet<Banner> Banners => Set<Banner>();
        public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
        public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
        public DbSet<DealerApplication> DealerApplications => Set<DealerApplication>();
        public DbSet<User> Users => Set<User>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<ProductCategory>().HasKey(x => new { x.ProductId, x.CategoryId });
            b.Entity<SecurityObject>().Property(x => x.SecurityObjectId).ValueGeneratedNever();
            b.Entity<ProductSeo>().ToTable("ProductSeo");
            b.Entity<Catalog>().Property(x => x.PageRatio).HasPrecision(6, 4);
        }
    }
}
