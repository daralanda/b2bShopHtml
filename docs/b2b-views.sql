-- Vitrin sitesinin b2b veritabanından (dbKareB2b) okuyacağı view'ler.
-- Fiyat, birim, stok, KDV, para birimi ve barkod bilgisi BİLEREK yoktur.
-- Vitrin kullanıcısına yalnızca bu view'lerde SELECT yetkisi verilir.

CREATE OR ALTER VIEW dbo.vwShopCategories AS
SELECT c.CategoryId,
       NULLIF(c.MainCategoryId, 0) AS ParentId,
       c.CategoryName              AS Name,
       CAST(CASE WHEN ISNULL(c.MainCategoryId, 0) = 0 THEN 1 ELSE 2 END AS tinyint) AS Level,
       c.IsActive
FROM dbo.Categories c;
GO

CREATE OR ALTER VIEW dbo.vwShopBrands AS
SELECT b.BrandId, b.BrandName AS Name, b.ImageUrl AS LogoUrl, b.Queno AS SortOrder
FROM dbo.Brands b;
GO

CREATE OR ALTER VIEW dbo.vwShopProducts AS
SELECT p.ProductId, p.ProductCode AS Code, p.ProductName AS Name,
       p.CategoryId, p.BrandId, p.Description, p.IsActive
FROM dbo.Products p;
GO

CREATE OR ALTER VIEW dbo.vwShopProductImages AS
SELECT i.ProductImageId, i.ProductId, i.ImageUrl, i.Queue AS SortOrder
FROM dbo.ProductImages i;
GO

-- Döviz kurları (vitrin üst bandı): her para biriminin en son alış/satış kuru
CREATE OR ALTER VIEW dbo.vwShopExchanges AS
SELECT x.CurrencyCode, x.Buying, x.Selling, x.TransactionDate
FROM (
    SELECT RTRIM(LTRIM(c.CurrencyCode)) AS CurrencyCode, e.Buying, e.Selling, e.TransactionDate,
           ROW_NUMBER() OVER (PARTITION BY RTRIM(LTRIM(c.CurrencyCode)) ORDER BY e.TransactionDate DESC, e.ExchangeId DESC) AS Sira
    FROM dbo.Exchanges e JOIN dbo.Currencies c ON c.CurrencyId = e.CurrencyId
) x
WHERE x.Sira = 1;
GO

-- Örnek yetki (kullanıcı adı ve parola yönetici tarafından belirlenir):
-- CREATE USER vitrin_okur FOR LOGIN vitrin_okur;
-- GRANT SELECT ON dbo.vwShopCategories    TO vitrin_okur;
-- GRANT SELECT ON dbo.vwShopBrands        TO vitrin_okur;
-- GRANT SELECT ON dbo.vwShopProducts      TO vitrin_okur;
-- GRANT SELECT ON dbo.vwShopProductImages TO vitrin_okur;
-- GRANT SELECT ON dbo.vwShopExchanges     TO vitrin_okur;
