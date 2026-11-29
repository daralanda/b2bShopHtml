-- Kare Vitrin: roller/yetkiler (b2b'deki yapı), vitrin kategori/marka tabloları, sosyal medya.
-- Çalıştırma: sqlcmd -S . -E -f 65001 -i 03_rol_kategori_marka_sosyal.sql
-- Kategori ve markalar ilk açılışta uygulama tarafından b2b'den bu tablolara aktarılır (Yönetim → Kategoriler → "b2b'den aktar").
USE dbKareShop;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- ---------- Kategoriler (2 kırılım) ----------
CREATE TABLE dbo.Categories (
    Id int IDENTITY PRIMARY KEY,
    ParentId int NULL CONSTRAINT FK_Categories_Parent REFERENCES dbo.Categories(Id),
    Name nvarchar(150) NOT NULL,
    B2bCategoryId int NULL,                 -- b2b'den aktarıldıysa kaynak Id (ürün eşleşmesi buradan)
    Description nvarchar(max) NULL, ImageUrl nvarchar(300) NULL,
    SortOrder int NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1,
    Slug nvarchar(200) NOT NULL CONSTRAINT UQ_Categories_Slug UNIQUE,
    MetaTitle nvarchar(70) NULL, MetaDescription nvarchar(160) NULL, H1 nvarchar(200) NULL,
    Canonical nvarchar(300) NULL, OgImageUrl nvarchar(300) NULL,
    NoIndex bit NOT NULL DEFAULT 0, UpdatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);
CREATE UNIQUE INDEX UQ_Categories_B2b ON dbo.Categories (B2bCategoryId) WHERE B2bCategoryId IS NOT NULL;

-- ---------- Markalar ----------
CREATE TABLE dbo.Brands (
    Id int IDENTITY PRIMARY KEY,
    Name nvarchar(150) NOT NULL,
    B2bBrandId int NULL,                    -- b2b'den aktarıldıysa kaynak Id (aynı adlı b2b markaları ada göre eşleşir)
    LogoUrl nvarchar(300) NULL, Description nvarchar(max) NULL,
    SortOrder int NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1,
    Slug nvarchar(200) NOT NULL CONSTRAINT UQ_Brands_Slug UNIQUE,
    MetaTitle nvarchar(70) NULL, MetaDescription nvarchar(160) NULL, H1 nvarchar(200) NULL,
    Canonical nvarchar(300) NULL, OgImageUrl nvarchar(300) NULL,
    NoIndex bit NOT NULL DEFAULT 0, UpdatedDate datetime2 NOT NULL DEFAULT SYSDATETIME()
);
CREATE UNIQUE INDEX UQ_Brands_B2b ON dbo.Brands (B2bBrandId) WHERE B2bBrandId IS NOT NULL;

-- Eski SEO tabloları yerini Categories / Brands'e bıraktı; ProductCategories artık vitrin kategori Id'si tutar
DROP TABLE IF EXISTS dbo.CategorySeo;
DROP TABLE IF EXISTS dbo.BrandSeo;
DELETE dbo.ProductCategories;

-- ---------- Sosyal medya ----------
CREATE TABLE dbo.SocialLinks (
    Id int IDENTITY PRIMARY KEY,
    Platform nvarchar(50) NOT NULL,         -- Instagram, Facebook ...
    Url nvarchar(300) NOT NULL,
    Icon nvarchar(50) NOT NULL,             -- boxicons sınıfı: bxl-instagram
    SortOrder int NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1
);
ALTER TABLE dbo.SiteSettings DROP COLUMN SocialLinks;

-- ---------- Roller ve yetkiler (b2b: Roles / SecurityObjects / RolePermissions) ----------
CREATE TABLE dbo.Roles (
    RoleId int IDENTITY PRIMARY KEY,
    RoleName nvarchar(100) NOT NULL,
    IsActive bit NOT NULL DEFAULT 1
);

CREATE TABLE dbo.SecurityObjects (
    SecurityObjectId int PRIMARY KEY,
    ObjectDisplayName nvarchar(100) NOT NULL,
    Queno int NOT NULL DEFAULT 0,
    IsMenu bit NOT NULL DEFAULT 1,
    MainSecurityObjectId int NOT NULL DEFAULT 0,   -- 0 = menü grubu (üst)
    Icon nvarchar(50) NULL,
    SeoUrl nvarchar(200) NULL                      -- /yonetim/slider (yetki bu adrese ve altına uygulanır)
);

CREATE TABLE dbo.RolePermissions (
    RolePermissionId int IDENTITY PRIMARY KEY,
    RoleId int NOT NULL CONSTRAINT FK_RolePermissions_Role REFERENCES dbo.Roles(RoleId) ON DELETE CASCADE,
    SecurityObjectId int NOT NULL CONSTRAINT FK_RolePermissions_Object REFERENCES dbo.SecurityObjects(SecurityObjectId),
    Selected bit NOT NULL DEFAULT 0,   -- görüntüleme
    Inserted bit NOT NULL DEFAULT 0,   -- ekleme
    Updated bit NOT NULL DEFAULT 0,    -- düzenleme
    Deleted bit NOT NULL DEFAULT 0,    -- silme
    CONSTRAINT UQ_RolePermissions UNIQUE (RoleId, SecurityObjectId)
);

ALTER TABLE dbo.Users ADD RoleId int NULL CONSTRAINT FK_Users_Role REFERENCES dbo.Roles(RoleId);
GO

INSERT dbo.SecurityObjects (SecurityObjectId, ObjectDisplayName, Queno, IsMenu, MainSecurityObjectId, Icon, SeoUrl) VALUES
 (1,  N'Katalog',              1, 1, 0, N'bx-package', NULL),
 (2,  N'İçerik',               2, 1, 0, N'bx-layout', NULL),
 (3,  N'Gelenler',             3, 1, 0, N'bx-envelope', NULL),
 (4,  N'Kullanıcı Yönetimi',   4, 1, 0, N'bx-group', NULL),
 (5,  N'Ayarlar',              5, 1, 0, N'bx-cog', NULL),
 (11, N'Ürünler',              1, 1, 1, N'bx-package', N'/yonetim/urun'),
 (12, N'Kategoriler',          2, 1, 1, N'bx-grid-alt', N'/yonetim/kategori'),
 (13, N'Markalar',             3, 1, 1, N'bx-badge-check', N'/yonetim/marka'),
 (21, N'Slider',               1, 1, 2, N'bx-images', N'/yonetim/slider'),
 (22, N'Banner',               2, 1, 2, N'bx-image', N'/yonetim/banner'),
 (23, N'Sayfalar',             3, 1, 2, N'bx-file', N'/yonetim/sayfa'),
 (24, N'Dijital Kataloglar',   4, 1, 2, N'bx-book-open', N'/yonetim/katalog'),
 (25, N'Sosyal Medya',         5, 1, 2, N'bx-share-alt', N'/yonetim/sosyal'),
 (31, N'Mesajlar',             1, 1, 3, N'bx-envelope', N'/yonetim/mesaj'),
 (32, N'Bayilik Başvuruları',  2, 1, 3, N'bx-user-plus', N'/yonetim/basvuru'),
 (41, N'Kullanıcı Grupları',   1, 1, 4, N'bx-group', N'/yonetim/rol'),
 (42, N'Kullanıcılar',         2, 1, 4, N'bx-user', N'/yonetim/kullanici'),
 (51, N'Site Ayarları',        1, 1, 5, N'bx-cog', N'/yonetim/ayarlar'),
 (52, N'301 Yönlendirmeler',   2, 1, 5, N'bx-transfer', N'/yonetim/yonlendirme'),
 (53, N'Görsel Yükleme',       3, 0, 5, N'bx-upload', N'/yonetim/yukle'),
 (54, N'Önbellek Yenileme',    4, 0, 5, N'bx-refresh', N'/yonetim/onbellek');

-- Yönetici: tüm yetkiler. Editör: içerik ve katalog, kullanıcı/ayar yok.
SET IDENTITY_INSERT dbo.Roles ON;
INSERT dbo.Roles (RoleId, RoleName, IsActive) VALUES (1, N'Yönetici', 1), (2, N'Editör', 1);
SET IDENTITY_INSERT dbo.Roles OFF;

INSERT dbo.RolePermissions (RoleId, SecurityObjectId, Selected, Inserted, Updated, Deleted)
SELECT 1, SecurityObjectId, 1, 1, 1, 1 FROM dbo.SecurityObjects WHERE SeoUrl IS NOT NULL;
INSERT dbo.RolePermissions (RoleId, SecurityObjectId, Selected, Inserted, Updated, Deleted)
SELECT 2, SecurityObjectId, 1, 1, 1, CASE WHEN SecurityObjectId IN (31, 32) THEN 0 ELSE 1 END
FROM dbo.SecurityObjects WHERE SeoUrl IS NOT NULL AND MainSecurityObjectId IN (1, 2, 3) OR SecurityObjectId = 53;

UPDATE dbo.Users SET RoleId = 1 WHERE RoleId IS NULL;
GO
