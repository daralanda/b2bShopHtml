-- Mail ayarları (b2b'deki MailSettings ile aynı yapı + bildirim adresi) ve panel ekranı.
-- Çalıştırma: sqlcmd -S . -E -I -f 65001 -i 05_mail_ayarlari.sql
USE dbKareShop;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID('dbo.MailSettings') IS NULL
CREATE TABLE dbo.MailSettings (
    MailSettingId int IDENTITY PRIMARY KEY,
    Host nvarchar(150) NOT NULL,
    Port int NOT NULL DEFAULT 587,
    Email nvarchar(150) NOT NULL,            -- gönderen hesap (SMTP kullanıcısı)
    Password nvarchar(200) NOT NULL,
    EnableSsl bit NOT NULL DEFAULT 1,
    SenderName nvarchar(100) NULL,           -- gönderen adı: "Kare El Aletleri"
    NotifyEmails nvarchar(500) NULL,         -- ek bildirim adresleri (virgülle); boşsa yalnızca yetkili yöneticiler
    IsActive bit NOT NULL DEFAULT 1
);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SecurityObjects WHERE SecurityObjectId = 55)
BEGIN
    INSERT dbo.SecurityObjects (SecurityObjectId, ObjectDisplayName, Queno, IsMenu, MainSecurityObjectId, Icon, SeoUrl)
    VALUES (55, N'Mail Ayarları', 3, 1, 5, N'bx-mail-send', N'/yonetim/mail');
    INSERT dbo.RolePermissions (RoleId, SecurityObjectId, Selected, Inserted, Updated, Deleted) VALUES (1, 55, 1, 1, 1, 1);
END
GO

-- b2b ile aynı mail hesabını kullan: vitrinde ayar yoksa b2b'deki MailSettings kopyalanır (aynı sunucu, b2b veritabanı adı dbKareB2b)
IF NOT EXISTS (SELECT 1 FROM dbo.MailSettings) AND OBJECT_ID('dbKareB2b.dbo.MailSettings') IS NOT NULL
    INSERT dbo.MailSettings (Host, Port, Email, Password, EnableSsl, SenderName, NotifyEmails, IsActive)
    SELECT TOP 1 Host, Port, Email, Password, EnableSsl, N'Kare El Aletleri', N'info@kareelaletleri.com', 1
    FROM dbKareB2b.dbo.MailSettings ORDER BY MailSettingId;
GO
