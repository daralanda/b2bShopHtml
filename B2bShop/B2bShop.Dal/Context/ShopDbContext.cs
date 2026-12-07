using B2bShop.Dal.Entity;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Mapping;
using System.Linq.Expressions;

namespace B2bShop.Dal.Context
{
    /// <summary>Vitrin veritabanı (dbKareShop) — okuma/yazma (linq2db)</summary>
    public class ShopDbContext(DataOptions<ShopDbContext> options) : DataConnection(options.Options)
    {
        public ITable<ProductCategory> ProductCategories => this.GetTable<ProductCategory>();
        public ITable<Category> Categories => this.GetTable<Category>();
        public ITable<Brand> Brands => this.GetTable<Brand>();
        public ITable<SocialLink> SocialLinks => this.GetTable<SocialLink>();
        public ITable<MailSetting> MailSettings => this.GetTable<MailSetting>();
        public ITable<Role> Roles => this.GetTable<Role>();
        public ITable<SecurityObject> SecurityObjects => this.GetTable<SecurityObject>();
        public ITable<RolePermission> RolePermissions => this.GetTable<RolePermission>();
        public ITable<ProductSeo> ProductSeos => this.GetTable<ProductSeo>();
        public ITable<UrlRedirect> UrlRedirects => this.GetTable<UrlRedirect>();
        public ITable<ContentPage> ContentPages => this.GetTable<ContentPage>();
        public ITable<Catalog> Catalogs => this.GetTable<Catalog>();
        public ITable<Slider> Sliders => this.GetTable<Slider>();
        public ITable<Banner> Banners => this.GetTable<Banner>();
        public ITable<SiteSetting> SiteSettings => this.GetTable<SiteSetting>();
        public ITable<ContactMessage> ContactMessages => this.GetTable<ContactMessage>();
        public ITable<DealerApplication> DealerApplications => this.GetTable<DealerApplication>();
        public ITable<User> Users => this.GetTable<User>();
        public ITable<Language> Languages => this.GetTable<Language>();
        public ITable<UiTranslation> UiTranslations => this.GetTable<UiTranslation>();
        public ITable<ProductTranslation> ProductTranslations => this.GetTable<ProductTranslation>();
        public ITable<CategoryTranslation> CategoryTranslations => this.GetTable<CategoryTranslation>();
        public ITable<BrandTranslation> BrandTranslations => this.GetTable<BrandTranslation>();
        public ITable<PageTranslation> PageTranslations => this.GetTable<PageTranslation>();

        /// <summary>Tablo eşlemeleri (tablo adı, anahtar, identity)</summary>
        public static readonly MappingSchema Sema = SemaOlustur();

        private static MappingSchema SemaOlustur()
        {
            var ms = new MappingSchema();
            var b = new FluentMappingBuilder(ms);
            b.Entity<ProductCategory>().HasTableName("ProductCategories").HasPrimaryKey(x => new { x.ProductId, x.CategoryId });
            b.Entity<Category>().HasTableName("Categories").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<Brand>().HasTableName("Brands").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<SocialLink>().HasTableName("SocialLinks").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<MailSetting>().HasTableName("MailSettings").HasIdentity(x => x.MailSettingId).HasPrimaryKey(x => x.MailSettingId);
            b.Entity<Role>().HasTableName("Roles").HasIdentity(x => x.RoleId).HasPrimaryKey(x => x.RoleId);
            b.Entity<SecurityObject>().HasTableName("SecurityObjects").HasPrimaryKey(x => x.SecurityObjectId);
            b.Entity<RolePermission>().HasTableName("RolePermissions").HasIdentity(x => x.RolePermissionId).HasPrimaryKey(x => x.RolePermissionId);
            b.Entity<ProductSeo>().HasTableName("ProductSeo").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<UrlRedirect>().HasTableName("UrlRedirects").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<ContentPage>().HasTableName("ContentPages").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<Catalog>().HasTableName("Catalogs").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id)
                .Property(x => x.PageRatio).HasPrecision(6).HasScale(4);
            b.Entity<Slider>().HasTableName("Sliders").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<Banner>().HasTableName("Banners").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<SiteSetting>().HasTableName("SiteSettings").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<ContactMessage>().HasTableName("ContactMessages").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<DealerApplication>().HasTableName("DealerApplications").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<User>().HasTableName("Users").HasIdentity(x => x.Id).HasPrimaryKey(x => x.Id);
            b.Entity<Language>().HasTableName("Languages").HasPrimaryKey(x => x.LanguageCode);
            b.Entity<UiTranslation>().HasTableName("UiTranslations").HasIdentity(x => x.UiTranslationId).HasPrimaryKey(x => x.UiTranslationId);
            b.Entity<ProductTranslation>().HasTableName("ProductTranslations").HasPrimaryKey(x => new { x.LanguageCode, x.ProductId });
            b.Entity<CategoryTranslation>().HasTableName("CategoryTranslations").HasPrimaryKey(x => new { x.LanguageCode, x.CategoryId });
            b.Entity<BrandTranslation>().HasTableName("BrandTranslations").HasPrimaryKey(x => new { x.LanguageCode, x.BrandId });
            b.Entity<PageTranslation>().HasTableName("PageTranslations").HasPrimaryKey(x => new { x.LanguageCode, x.PageId });
            b.Build();
            return ms;
        }

        /// <summary>Kaydı ekler; identity kolonu varsa üretilen Id'yi nesneye yazar.</summary>
        public T Ekle<T>(T kayit) where T : class
        {
            var kimlik = MappingSchema.GetEntityDescriptor(typeof(T)).Columns.FirstOrDefault(c => c.IsIdentity);
            if (kimlik == null) { this.Insert(kayit); return kayit; }
            var id = this.InsertWithIdentity(kayit);
            kimlik.MemberAccessor.SetValue(kayit, Convert.ChangeType(id, kimlik.MemberType));
            return kayit;
        }

        /// <summary>Tek kolonlu birincil anahtarla kayıt getirir.</summary>
        public T? Bul<T>(object anahtar) where T : class
        {
            var pk = MappingSchema.GetEntityDescriptor(typeof(T)).Columns.Single(c => c.IsPrimaryKey);
            var p = Expression.Parameter(typeof(T), "x");
            var govde = Expression.Equal(Expression.MakeMemberAccess(p, pk.MemberInfo), Expression.Constant(Convert.ChangeType(anahtar, pk.MemberType), pk.MemberType));
            return this.GetTable<T>().FirstOrDefault(Expression.Lambda<Func<T, bool>>(govde, p));
        }
    }
}
