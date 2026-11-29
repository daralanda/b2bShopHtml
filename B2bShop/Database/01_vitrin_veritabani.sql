-- Kare Vitrin veritabanı (b2b'den ayrı). Şema: docs/veritabani-semasi.xlsx
-- Kategori, marka, ürün ve görseller b2b'den view ile okunur (docs/b2b-views.sql); burada yalnızca Id'leri tutulur.
IF DB_ID('dbKareShop') IS NULL CREATE DATABASE dbKareShop;
GO
USE dbKareShop;
GO

-- ---------- Ürün ↔ kategori (çoklu) ve SEO ----------
CREATE TABLE dbo.ProductCategories (
    ProductId  int NOT NULL,              -- b2b ProductId
    CategoryId int NOT NULL,              -- b2b CategoryId
    IsPrimary  bit NOT NULL DEFAULT 0,    -- breadcrumb ve canonical bu kategoriye göre
    SortOrder  int NOT NULL DEFAULT 0,
    CONSTRAINT PK_ProductCategories PRIMARY KEY (ProductId, CategoryId)
);
CREATE INDEX IX_ProductCategories_Category ON dbo.ProductCategories (CategoryId, SortOrder);

CREATE TABLE dbo.CategorySeo (
    Id int IDENTITY PRIMARY KEY,
    CategoryId int NOT NULL CONSTRAINT UQ_CategorySeo_Category UNIQUE,
    Description nvarchar(max) NULL, ImageUrl nvarchar(300) NULL,
    SortOrder int NOT NULL DEFAULT 0, IsVisible bit NOT NULL DEFAULT 1,
    Slug nvarchar(200) NOT NULL CONSTRAINT UQ_CategorySeo_Slug UNIQUE,
    MetaTitle nvarchar(70) NULL, MetaDescription nvarchar(160) NULL, H1 nvarchar(200) NULL,
    Canonical nvarchar(300) NULL, OgImageUrl nvarchar(300) NULL,
    NoIndex bit NOT NULL DEFAULT 0, UpdatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.BrandSeo (
    Id int IDENTITY PRIMARY KEY,
    BrandId int NOT NULL CONSTRAINT UQ_BrandSeo_Brand UNIQUE,
    Description nvarchar(max) NULL, IsVisible bit NOT NULL DEFAULT 1,
    Slug nvarchar(200) NOT NULL CONSTRAINT UQ_BrandSeo_Slug UNIQUE,
    MetaTitle nvarchar(70) NULL, MetaDescription nvarchar(160) NULL, H1 nvarchar(200) NULL,
    Canonical nvarchar(300) NULL, OgImageUrl nvarchar(300) NULL,
    NoIndex bit NOT NULL DEFAULT 0, UpdatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.ProductSeo (
    Id int IDENTITY PRIMARY KEY,
    ProductId int NOT NULL CONSTRAINT UQ_ProductSeo_Product UNIQUE,
    ShortDescription nvarchar(500) NULL,
    IsNew bit NOT NULL DEFAULT 0, IsVisible bit NOT NULL DEFAULT 1,
    Slug nvarchar(200) NOT NULL CONSTRAINT UQ_ProductSeo_Slug UNIQUE,
    MetaTitle nvarchar(70) NULL, MetaDescription nvarchar(160) NULL, H1 nvarchar(200) NULL,
    Canonical nvarchar(300) NULL, OgImageUrl nvarchar(300) NULL,
    NoIndex bit NOT NULL DEFAULT 0, UpdatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.UrlRedirects (
    Id int IDENTITY PRIMARY KEY,
    OldUrl nvarchar(400) NOT NULL CONSTRAINT UQ_UrlRedirects_Old UNIQUE,
    NewUrl nvarchar(400) NOT NULL,
    StatusCode smallint NOT NULL DEFAULT 301,
    HitCount int NOT NULL DEFAULT 0,
    CreatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);

-- ---------- İçerik ----------
CREATE TABLE dbo.ContentPages (
    Id int IDENTITY PRIMARY KEY,
    Title nvarchar(150) NOT NULL, Content nvarchar(max) NOT NULL,
    FooterGroup tinyint NULL,              -- 1 Kurumsal, 2 Sözleşmeler, 3 Müşteri Hizmetleri
    SortOrder int NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1,
    Slug nvarchar(200) NOT NULL CONSTRAINT UQ_ContentPages_Slug UNIQUE,
    MetaTitle nvarchar(70) NULL, MetaDescription nvarchar(160) NULL, H1 nvarchar(200) NULL,
    Canonical nvarchar(300) NULL, OgImageUrl nvarchar(300) NULL,
    NoIndex bit NOT NULL DEFAULT 0, UpdatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.Catalogs (
    Id int IDENTITY PRIMARY KEY,
    Title nvarchar(150) NOT NULL, PdfUrl nvarchar(300) NULL, CoverUrl nvarchar(300) NULL,
    PageFolder nvarchar(300) NOT NULL, PageCount int NOT NULL, PageRatio decimal(6,4) NOT NULL,
    SortOrder int NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1,
    Slug nvarchar(200) NOT NULL CONSTRAINT UQ_Catalogs_Slug UNIQUE,
    MetaTitle nvarchar(70) NULL, MetaDescription nvarchar(160) NULL, H1 nvarchar(200) NULL,
    Canonical nvarchar(300) NULL, OgImageUrl nvarchar(300) NULL,
    NoIndex bit NOT NULL DEFAULT 0, UpdatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.Sliders (
    Id int IDENTITY PRIMARY KEY,
    Title nvarchar(150) NULL, ImageUrl nvarchar(300) NOT NULL, MobileImageUrl nvarchar(300) NULL,
    LinkUrl nvarchar(300) NULL, SortOrder int NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1
);

CREATE TABLE dbo.Banners (
    Id int IDENTITY PRIMARY KEY,
    Title nvarchar(150) NULL, ImageUrl nvarchar(300) NOT NULL, LinkUrl nvarchar(300) NULL,
    Position tinyint NOT NULL DEFAULT 1,   -- 1 üst, 2 alt
    SortOrder int NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1
);

CREATE TABLE dbo.SiteSettings (
    Id int IDENTITY PRIMARY KEY,
    CompanyName nvarchar(150) NOT NULL, LogoUrl nvarchar(300) NULL,
    Phone nvarchar(30) NULL, Email nvarchar(150) NULL, Address nvarchar(500) NULL,
    MapEmbed nvarchar(1000) NULL, B2bUrl nvarchar(300) NULL, SocialLinks nvarchar(1000) NULL,
    DefaultMetaTitle nvarchar(70) NULL, DefaultMetaDescription nvarchar(160) NULL, TitleSuffix nvarchar(50) NULL,
    GoogleAnalyticsId nvarchar(30) NULL, GoogleVerification nvarchar(100) NULL,
    RobotsTxt nvarchar(2000) NULL, OrganizationJsonLd nvarchar(max) NULL
);

-- ---------- Formlar ----------
CREATE TABLE dbo.ContactMessages (
    Id int IDENTITY PRIMARY KEY,
    ProductId int NULL,
    FullName nvarchar(150) NOT NULL, Company nvarchar(150) NULL,
    Email nvarchar(150) NOT NULL, Phone nvarchar(30) NULL,
    Message nvarchar(2000) NOT NULL, IpAddress nvarchar(45) NULL,
    IsRead bit NOT NULL DEFAULT 0, CreatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.DealerApplications (
    Id int IDENTITY PRIMARY KEY,
    CompanyName nvarchar(200) NOT NULL, TaxOffice nvarchar(100) NULL, TaxNumber nvarchar(20) NULL,
    ContactName nvarchar(150) NOT NULL, Email nvarchar(150) NOT NULL, Phone nvarchar(30) NOT NULL,
    City nvarchar(50) NULL, District nvarchar(50) NULL, Address nvarchar(500) NULL,
    Status tinyint NOT NULL DEFAULT 0,     -- 0 yeni, 1 onay, 2 red
    CreatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);

-- ---------- Yönetim ----------
CREATE TABLE dbo.Users (
    Id int IDENTITY PRIMARY KEY,
    FullName nvarchar(150) NOT NULL,
    Email nvarchar(150) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash nvarchar(200) NOT NULL,
    IsActive bit NOT NULL DEFAULT 1, LastLoginDate datetime2 NULL
);
GO

-- ---------- Başlangıç verisi ----------
INSERT dbo.SiteSettings (CompanyName, LogoUrl, Phone, Email, Address, B2bUrl, DefaultMetaTitle, DefaultMetaDescription, TitleSuffix)
VALUES (N'Kare El Aletleri', N'/assets/images/logo.png', N'0 (312) 000 00 00', N'info@kareelaletleri.com',
        N'Örnek Mah. Sanayi Cad. No:12, Ostim / Ankara', N'https://b2b.kareelaletleri.com',
        N'Kare El Aletleri — El Aletleri ve Hırdavat', N'El aletleri, elektrikli aletler ve hırdavat ürünleri. Bayilerimize özel B2B sipariş portalı.', N' — Kare El Aletleri');

INSERT dbo.ContentPages (Title, Content, FooterGroup, SortOrder, Slug) VALUES
 (N'Hakkımızda', N'<p>Kare El Aletleri hakkında bilgi.</p>', 1, 1, N'hakkimizda'),
 (N'Misyonumuz', N'<p>Misyonumuz.</p>', 1, 2, N'misyonumuz'),
 (N'Vizyonumuz', N'<p>Vizyonumuz.</p>', 1, 3, N'vizyonumuz'),
 (N'Ön Bilgilendirme Formu', N'<p>Ön bilgilendirme formu.</p>', 2, 1, N'on-bilgilendirme-formu'),
 (N'Mesafeli Satış Sözleşmesi', N'<p>Mesafeli satış sözleşmesi.</p>', 2, 2, N'mesafeli-satis-sozlesmesi'),
 (N'KVKK Aydınlatma ve Gizlilik Politikası', N'<p>KVKK metni.</p>', 2, 3, N'kvkk'),
 (N'Tüketici Hakları, Cayma ve İade Koşulları', N'<p>Cayma ve iade koşulları.</p>', 3, 1, N'cayma-ve-iade-kosullari'),
 (N'Kargo ve Teslimat Koşulları', N'<p>Kargo ve teslimat koşulları.</p>', 3, 2, N'kargo-ve-teslimat-kosullari');

INSERT dbo.Catalogs (Title, PdfUrl, PageFolder, PageCount, PageRatio, SortOrder, Slug, MetaDescription)
VALUES (N'KARE Ürün Kataloğu 2026', NULL, N'/assets/kataloglar/kare-2026', 136, 1.4144, 1, N'kare-urun-katalogu-2026', N'Kare El Aletleri 2026 dijital ürün kataloğu, 136 sayfa.');
GO
