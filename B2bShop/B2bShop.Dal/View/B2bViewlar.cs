namespace B2bShop.Dal.View
{
    // b2b veritabanındaki salt okunur view'ler (Database/02_b2b_views.sql).
    // Fiyat, birim, stok, KDV ve barkod bilgisi bilerek yoktur.

    public class VwCategory
    {
        public int CategoryId { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; } = "";
        public byte Level { get; set; }
        public bool IsActive { get; set; }
    }

    public class VwBrand
    {
        public int BrandId { get; set; }
        public string Name { get; set; } = "";
        public string? LogoUrl { get; set; }
        public int? SortOrder { get; set; }
    }

    public class VwProduct
    {
        public int ProductId { get; set; }
        public string? Code { get; set; }
        public string Name { get; set; } = "";
        public int? CategoryId { get; set; }
        public int? BrandId { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>En son döviz kuru (vitrin üst bandı)</summary>
    public class VwExchange
    {
        public string CurrencyCode { get; set; } = "";
        public decimal Buying { get; set; }
        public decimal Selling { get; set; }
        public DateTime TransactionDate { get; set; }
    }

    public class VwProductImage
    {
        public int ProductImageId { get; set; }
        public int ProductId { get; set; }
        public string ImageUrl { get; set; } = "";
        public int? SortOrder { get; set; }
    }
}
