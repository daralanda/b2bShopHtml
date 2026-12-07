-- Vitrinin çoklu dil tabloları (kendi veritabanı: dbKareShop) ve "Dil Yönetimi" panel ekranı.
-- Kaynak dil Türkçe ('tr'): sayfadaki Türkçe metin sözlükte anahtar aranır, çevirisi yoksa Türkçe kalır.
-- Varsa b2b'deki (dbKareB2b) eski dil verileri bir kez kopyalanır (b2b'den dil özelliği kaldırılmadan önce çalıştırılmalı).
USE dbKareShop;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
IF OBJECT_ID('dbo.Languages') IS NULL
BEGIN
    CREATE TABLE dbo.Languages (LanguageCode nvarchar(10) NOT NULL PRIMARY KEY, LanguageName nvarchar(60) NOT NULL, IsActive bit NOT NULL DEFAULT 1, Queno int NOT NULL DEFAULT 0);
    INSERT dbo.Languages (LanguageCode, LanguageName, IsActive, Queno) VALUES (N'tr', N'Türkçe', 1, 0), (N'en', N'English', 1, 1);
END
GO
IF OBJECT_ID('dbo.UiTranslations') IS NULL
BEGIN
    CREATE TABLE dbo.UiTranslations (UiTranslationId int IDENTITY PRIMARY KEY, LanguageCode nvarchar(10) NOT NULL, SourceText nvarchar(400) NOT NULL, TargetText nvarchar(400) NULL);
    CREATE UNIQUE INDEX UX_UiTranslations_Lang_Source ON dbo.UiTranslations (LanguageCode, SourceText);
END
GO
IF OBJECT_ID('dbo.ProductTranslations') IS NULL
    CREATE TABLE dbo.ProductTranslations (LanguageCode nvarchar(10) NOT NULL, ProductId int NOT NULL, ProductName nvarchar(400) NULL, CONSTRAINT PK_ProductTranslations PRIMARY KEY (LanguageCode, ProductId));
IF OBJECT_ID('dbo.CategoryTranslations') IS NULL
    CREATE TABLE dbo.CategoryTranslations (LanguageCode nvarchar(10) NOT NULL, CategoryId int NOT NULL, CategoryName nvarchar(400) NULL, CONSTRAINT PK_CategoryTranslations PRIMARY KEY (LanguageCode, CategoryId));
IF OBJECT_ID('dbo.BrandTranslations') IS NULL
    CREATE TABLE dbo.BrandTranslations (LanguageCode nvarchar(10) NOT NULL, BrandId int NOT NULL, BrandName nvarchar(400) NULL, CONSTRAINT PK_BrandTranslations PRIMARY KEY (LanguageCode, BrandId));
GO
IF NOT EXISTS (SELECT 1 FROM dbo.SecurityObjects WHERE SecurityObjectId = 56)
BEGIN
    INSERT dbo.SecurityObjects (SecurityObjectId, ObjectDisplayName, Queno, IsMenu, MainSecurityObjectId, Icon, SeoUrl)
    VALUES (56, N'Dil Yönetimi', 5, 1, 5, N'bx-globe', N'/yonetim/dil');
    INSERT dbo.RolePermissions (RoleId, SecurityObjectId, Selected, Inserted, Updated, Deleted) VALUES (1, 56, 1, 1, 1, 1);
END
GO
-- b2b'deki eski verileri kopyala (yoksa atlanır)
IF OBJECT_ID('dbKareB2b.dbo.UiTranslations') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UiTranslations)
BEGIN
    INSERT dbo.Languages (LanguageCode, LanguageName, IsActive, Queno)
    SELECT LanguageCode, LanguageName, IsActive, Queno FROM dbKareB2b.dbo.Languages s WHERE NOT EXISTS (SELECT 1 FROM dbo.Languages x WHERE x.LanguageCode = s.LanguageCode);
    INSERT dbo.UiTranslations (LanguageCode, SourceText, TargetText)
    SELECT LanguageCode, SourceText, TargetText FROM dbKareB2b.dbo.UiTranslations;
    INSERT dbo.ProductTranslations (LanguageCode, ProductId, ProductName)
    SELECT LanguageCode, ProductId, ProductName FROM dbKareB2b.dbo.ProductTranslations WHERE ProductName IS NOT NULL;
    -- kategori/marka: b2b Id → vitrin Id (B2bCategoryId / B2bBrandId)
    INSERT dbo.CategoryTranslations (LanguageCode, CategoryId, CategoryName)
    SELECT t.LanguageCode, c.Id, MAX(t.CategoryName) FROM dbKareB2b.dbo.CategoryTranslations t JOIN dbo.Categories c ON c.B2bCategoryId = t.CategoryId WHERE t.CategoryName IS NOT NULL GROUP BY t.LanguageCode, c.Id;
    INSERT dbo.BrandTranslations (LanguageCode, BrandId, BrandName)
    SELECT t.LanguageCode, b.Id, MAX(t.BrandName) FROM dbKareB2b.dbo.BrandTranslations t JOIN dbo.Brands b ON b.B2bBrandId = t.BrandId WHERE t.BrandName IS NOT NULL GROUP BY t.LanguageCode, b.Id;
END
GO

-- Sayfa içerikleri (Hakkımızda vb.) çevirisi: çevirisi/alanı boşsa Türkçe gösterilir
IF OBJECT_ID('dbo.PageTranslations') IS NULL
    CREATE TABLE dbo.PageTranslations (
        LanguageCode nvarchar(10) NOT NULL, PageId int NOT NULL,
        Title nvarchar(300) NULL, Content nvarchar(max) NULL, MetaTitle nvarchar(300) NULL, MetaDescription nvarchar(500) NULL,
        CONSTRAINT PK_PageTranslations PRIMARY KEY (LanguageCode, PageId));
GO
