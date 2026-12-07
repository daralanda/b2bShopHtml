namespace B2bShop.Dal.Entity
{
    // Vitrin veritabanı (dbKareShop) tabloları. Ürün/kategori/marka Id'leri b2b'deki Id'lerdir.

    /// <summary>SEO alanları olan tabloların ortak kolonları</summary>
    public abstract class SeoAlanlari
    {
        public string Slug { get; set; } = "";
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? H1 { get; set; }
        public string? Canonical { get; set; }
        public string? OgImageUrl { get; set; }
        public bool NoIndex { get; set; }
        public DateTime UpdatedDate { get; set; } = DateTime.Now;
    }

    public class ProductCategory
    {
        public int ProductId { get; set; }
        public int CategoryId { get; set; }
        public bool IsPrimary { get; set; }
        public int SortOrder { get; set; }
    }

    /// <summary>Vitrin kategorisi (2 kırılım). b2b'den aktarılanlarda B2bCategoryId dolu; yenileri panelden eklenir.</summary>
    public class Category : SeoAlanlari
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; } = "";
        public int? B2bCategoryId { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Vitrin markası. b2b'den aktarılanlarda B2bBrandId dolu (aynı adlı b2b markaları ada göre eşleşir).</summary>
    public class Brand : SeoAlanlari
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int? B2bBrandId { get; set; }
        public string? LogoUrl { get; set; }
        public string? Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>SMTP ayarı (b2b MailSettings ile aynı) + ek bildirim adresleri</summary>
    public class MailSetting
    {
        public int MailSettingId { get; set; }
        public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public bool EnableSsl { get; set; } = true;
        public string? SenderName { get; set; }
        public string? NotifyEmails { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class SocialLink
    {
        public int Id { get; set; }
        public string Platform { get; set; } = "";
        public string Url { get; set; } = "";
        public string Icon { get; set; } = "bx-link";
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    // ---- Roller ve yetkiler (b2b ile aynı yapı) ----
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = "";
        public bool IsActive { get; set; } = true;
    }

    public class SecurityObject
    {
        public int SecurityObjectId { get; set; }
        public string ObjectDisplayName { get; set; } = "";
        public int Queno { get; set; }
        public bool IsMenu { get; set; }
        public int MainSecurityObjectId { get; set; }
        public string? Icon { get; set; }
        public string? SeoUrl { get; set; }
    }

    public class RolePermission
    {
        public int RolePermissionId { get; set; }
        public int RoleId { get; set; }
        public int SecurityObjectId { get; set; }
        public bool Selected { get; set; }
        public bool Inserted { get; set; }
        public bool Updated { get; set; }
        public bool Deleted { get; set; }
    }

    public class ProductSeo : SeoAlanlari
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string? ShortDescription { get; set; }
        public bool IsNew { get; set; }
        public bool IsVisible { get; set; } = true;
    }

    public class UrlRedirect
    {
        public int Id { get; set; }
        public string OldUrl { get; set; } = "";
        public string NewUrl { get; set; } = "";
        public short StatusCode { get; set; } = 301;
        public int HitCount { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    public class ContentPage : SeoAlanlari
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Content { get; set; } = "";
        public byte? FooterGroup { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class Catalog : SeoAlanlari
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? PdfUrl { get; set; }
        public string? CoverUrl { get; set; }
        public string PageFolder { get; set; } = "";
        public int PageCount { get; set; }
        public decimal PageRatio { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class Slider
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string ImageUrl { get; set; } = "";
        public string? MobileImageUrl { get; set; }
        public string? LinkUrl { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class Banner
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string ImageUrl { get; set; } = "";
        public string? LinkUrl { get; set; }
        public byte Position { get; set; } = 1;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class SiteSetting
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = "";
        public string? LogoUrl { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? MapEmbed { get; set; }
        public string? B2bUrl { get; set; }
        public string? DefaultMetaTitle { get; set; }
        public string? DefaultMetaDescription { get; set; }
        public string? TitleSuffix { get; set; }
        public string? GoogleAnalyticsId { get; set; }
        public string? GoogleVerification { get; set; }
        public string? RobotsTxt { get; set; }
        public string? OrganizationJsonLd { get; set; }
        public int CacheMinutes { get; set; } = 10;
    }

    public class ContactMessage
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string FullName { get; set; } = "";
        public string? Company { get; set; }
        public string Email { get; set; } = "";
        public string? Phone { get; set; }
        public string Message { get; set; } = "";
        public string? IpAddress { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    public class DealerApplication
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = "";
        public string? TaxOffice { get; set; }
        public string? TaxNumber { get; set; }
        public string ContactName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string? City { get; set; }
        public string? District { get; set; }
        public string? Address { get; set; }
        public byte Status { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public int? RoleId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? LastLoginDate { get; set; }
    }
}
