-- Vitrin sitesinin b2b veritabanına bağlanacağı SALT OKUNUR kullanıcı.
-- Bu kullanıcı yalnızca vwShop* view'lerini okuyabilir: tablolara, fiyatlara, kullanıcılara ve siparişlere erişemez, hiçbir şey yazamaz.
-- Vitrin sunucusu ele geçirilse bile b2b verisi değiştirilemez ve fiyat/cari bilgisi okunamaz.
--
-- Çalıştırma (sysadmin yetkisiyle): sqlcmd -S . -E -I -f 65001 -v PAROLA="<güçlü parola>" -i 06_b2b_salt_okunur_kullanici.sql
-- Sonra vitrinin appsettings.Local.json dosyasında:
--   "B2bConnection": "Server=...;Database=dbKareB2b;User Id=vitrin_okur;Password=<aynı parola>;TrustServerCertificate=True;ApplicationIntent=ReadOnly;"
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'vitrin_okur')
    CREATE LOGIN vitrin_okur WITH PASSWORD = N'$(PAROLA)', CHECK_POLICY = ON, DEFAULT_DATABASE = dbKareB2b;
ELSE
    ALTER LOGIN vitrin_okur WITH PASSWORD = N'$(PAROLA)';
GO

USE dbKareB2b;
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'vitrin_okur')
    CREATE USER vitrin_okur FOR LOGIN vitrin_okur;
GO
-- Yalnızca vitrin view'leri
GRANT SELECT ON dbo.vwShopCategories    TO vitrin_okur;
GRANT SELECT ON dbo.vwShopBrands        TO vitrin_okur;
GRANT SELECT ON dbo.vwShopProducts      TO vitrin_okur;
GRANT SELECT ON dbo.vwShopProductImages TO vitrin_okur;
GRANT SELECT ON dbo.vwShopExchanges     TO vitrin_okur;
-- Eski sürümlerden kalmış olabilecek geniş yetkiler kaldırılır
IF IS_ROLEMEMBER('db_datareader', 'vitrin_okur') = 1 ALTER ROLE db_datareader DROP MEMBER vitrin_okur;
IF IS_ROLEMEMBER('db_datawriter', 'vitrin_okur') = 1 ALTER ROLE db_datawriter DROP MEMBER vitrin_okur;
IF IS_ROLEMEMBER('db_owner', 'vitrin_okur') = 1 ALTER ROLE db_owner DROP MEMBER vitrin_okur;
GO

-- Kontrol: vitrin_okur'un yetkileri
SELECT pr.name AS Kullanici, pe.permission_name AS Yetki, OBJECT_NAME(pe.major_id) AS Nesne
FROM sys.database_permissions pe JOIN sys.database_principals pr ON pr.principal_id = pe.grantee_principal_id
WHERE pr.name = N'vitrin_okur';
GO
