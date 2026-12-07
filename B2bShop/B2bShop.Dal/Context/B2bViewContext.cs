using B2bShop.Dal.View;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Mapping;

namespace B2bShop.Dal.Context
{
    /// <summary>b2b veritabanı — yalnızca vwShop* view'leri, salt okunur. Bu sınıf üzerinden yazma yapılmaz.</summary>
    public class B2bViewContext(DataOptions<B2bViewContext> options) : DataConnection(options.Options)
    {
        public ITable<VwCategory> Categories => this.GetTable<VwCategory>();
        public ITable<VwBrand> Brands => this.GetTable<VwBrand>();
        public ITable<VwProduct> Products => this.GetTable<VwProduct>();
        public ITable<VwProductImage> ProductImages => this.GetTable<VwProductImage>();
        public ITable<VwExchange> Exchanges => this.GetTable<VwExchange>();

        public static readonly MappingSchema Sema = SemaOlustur();

        private static MappingSchema SemaOlustur()
        {
            var ms = new MappingSchema();
            var b = new FluentMappingBuilder(ms);
            b.Entity<VwCategory>().HasTableName("vwShopCategories").HasPrimaryKey(x => x.CategoryId);
            b.Entity<VwBrand>().HasTableName("vwShopBrands").HasPrimaryKey(x => x.BrandId);
            b.Entity<VwProduct>().HasTableName("vwShopProducts").HasPrimaryKey(x => x.ProductId);
            b.Entity<VwProductImage>().HasTableName("vwShopProductImages").HasPrimaryKey(x => x.ProductImageId);
            b.Entity<VwExchange>().HasTableName("vwShopExchanges").HasPrimaryKey(x => x.CurrencyCode);
            b.Build();
            return ms;
        }
    }
}
