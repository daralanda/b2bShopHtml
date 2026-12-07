namespace B2bShop.Dal.Entity
{
    // Çoklu dil (vitrinin kendi tabloları, Database/09_dil.sql). Kaynak dil Türkçe ('tr').
    public class Language { public string LanguageCode { get; set; } = ""; public string LanguageName { get; set; } = ""; public bool IsActive { get; set; } = true; public int Queno { get; set; } }
    public class UiTranslation { public int UiTranslationId { get; set; } public string LanguageCode { get; set; } = ""; public string SourceText { get; set; } = ""; public string? TargetText { get; set; } }
    public class ProductTranslation { public string LanguageCode { get; set; } = ""; public int ProductId { get; set; } public string? ProductName { get; set; } }
    public class CategoryTranslation { public string LanguageCode { get; set; } = ""; public int CategoryId { get; set; } public string? CategoryName { get; set; } }
    public class BrandTranslation { public string LanguageCode { get; set; } = ""; public int BrandId { get; set; } public string? BrandName { get; set; } }
}

namespace B2bShop.Dal.Entity
{
    /// <summary>Kurumsal/içerik sayfası çevirisi; boş alan Türkçe asıl kayda düşer</summary>
    public class PageTranslation { public string LanguageCode { get; set; } = ""; public int PageId { get; set; } public string? Title { get; set; } public string? Content { get; set; } public string? MetaTitle { get; set; } public string? MetaDescription { get; set; } }
}
