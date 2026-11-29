-- Eski siteden (WordPress, kareelaletleri.com) kalan Google adreslerinin yeni siteye 301 yönlendirmesi.
-- Kaynak: eski sitenin sitemap.xml'i (140 adres). Tekrar çalıştırılabilir: yalnızca eksik kayıtlar eklenir.
--   * Eski kategoriler aynı adla vitrin kategorisi olarak açılır, ürünler ada göre bu kategorilere eklenir (ek kategori; b2b kategorisi değişmez).
--   * Eski ürün grubu sayfaları (/urun/...) kendi eski kategorisinin yeni sayfasına gider.
--   * PDF fiyat listeleri ve kataloglar → /kataloglar
--   * /feed adresleri → bağlı olduğu sayfanın yeni adresi
--   * Sondaki "/" uygulamada ayrıca kaldırılır (YonlendirmeMiddleware).
-- Ürün eşlemesi b2b view'ini okur: @b2bDb aynı sunucudaki b2b veritabanı adı olmalı.
-- Çalıştırma: sqlcmd -S . -E -I -f 65001 -i 04_eski_site_yonlendirmeleri.sql
USE dbKareShop;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
GO

-- ---------- 1) Eski kategoriler (slug aynı kalır) ve ürün anahtar kelimeleri ----------
DECLARE @kat TABLE (Slug nvarchar(200), Ad nvarchar(150), Sira int);
INSERT @kat VALUES
 (N'genel-el-aletleri', N'Genel El Aletleri', 10),
 (N'kablo-grubu',       N'Kablo Grubu', 11),
 (N'kimyasal-grubu',    N'Kimyasal Grubu', 12),
 (N'el-aletleri',       N'El Aletleri', 13),
 (N'olcu-aletleri',     N'Ölçü Aletleri', 14);
-- pirinc-fittings-pnomatik: b2b'de karşılığı yok → Bağlantı Elemanları'na yönlenir

DECLARE @kelime TABLE (Slug nvarchar(200), Kelime nvarchar(50));
INSERT @kelime VALUES
 (N'genel-el-aletleri', N'ZIMPARA'), (N'genel-el-aletleri', N'MAKET BICA'), (N'genel-el-aletleri', N'TOZ MASKE'),
 (N'genel-el-aletleri', N'KABLO BAG'), (N'genel-el-aletleri', N'PAFTA'),
 (N'kablo-grubu', N'KABLO'), (N'kablo-grubu', N'TTR'),
 (N'kimyasal-grubu', N'SILIKON'), (N'kimyasal-grubu', N'KOPUK'), (N'kimyasal-grubu', N'YAPISTIRICI'),
 (N'kimyasal-grubu', N'TINER'), (N'kimyasal-grubu', N'SPREY'), (N'kimyasal-grubu', N'FIXOMEX'),
 (N'el-aletleri', N'PPRC'), (N'el-aletleri', N'KAYNAK MAK'),
 (N'olcu-aletleri', N'KUMPAS'), (N'olcu-aletleri', N'SERIT METRE'), (N'olcu-aletleri', N'CELIK METRE'), (N'olcu-aletleri', N'TERAZI');

-- Eşleşen ürünler (b2b view, Türkçe karakter ve büyük/küçük harf duyarsız)
DECLARE @esle TABLE (Slug nvarchar(200), ProductId int);
INSERT @esle
SELECT DISTINCT k.Slug, p.ProductId
FROM @kelime k
JOIN dbKareB2b.dbo.vwShopProducts p ON p.IsActive = 1
     AND p.Name COLLATE Turkish_CI_AI LIKE N'%' + k.Kelime + N'%' COLLATE Turkish_CI_AI;

-- Ürünü olan kategorileri aç (yoksa ekle)
INSERT dbo.Categories (Name, Slug, SortOrder, IsActive, UpdatedDate)
SELECT k.Ad, k.Slug, k.Sira, 1, SYSDATETIME() FROM @kat k
WHERE EXISTS (SELECT 1 FROM @esle e WHERE e.Slug = k.Slug)
  AND NOT EXISTS (SELECT 1 FROM dbo.Categories c WHERE c.Slug = k.Slug);

-- Ürünleri ek kategori olarak bağla (b2b'deki ana kategori ve breadcrumb değişmez)
INSERT dbo.ProductCategories (ProductId, CategoryId, IsPrimary, SortOrder)
SELECT DISTINCT e.ProductId, c.Id, 0, 99
FROM @esle e JOIN dbo.Categories c ON c.Slug = e.Slug AND c.ParentId IS NULL
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductCategories x WHERE x.ProductId = e.ProductId AND x.CategoryId = c.Id);

SELECT k.Slug, COUNT(e.ProductId) AS UrunSayisi FROM @kat k LEFT JOIN @esle e ON e.Slug = k.Slug GROUP BY k.Slug;
GO

-- ---------- 2) Eski adresler ----------
DECLARE @eski TABLE (Yol nvarchar(400) PRIMARY KEY);
INSERT @eski (Yol) VALUES
 (N'/feed'),
 (N'/comments/feed'),
 (N'/hakkimizda'),
 (N'/urunler'),
 (N'/urun-kategori/pirinc-fittings-pnomatik'),
 (N'/urun-kategori/genel-el-aletleri'),
 (N'/urun-kategori/kablo-grubu'),
 (N'/urun-kategori/kimyasal-grubu'),
 (N'/urun-kategori/el-aletleri'),
 (N'/urun-kategori/olcu-aletleri'),
 (N'/markalar'),
 (N'/hyensig-logolar'),
 (N'/bayiler'),
 (N'/e-katalog'),
 (N'/bayi-girisi'),
 (N'/kampanyalar'),
 (N'/bize-ulasin'),
 (N'/navigasyon'),
 (N'/wp-content/uploads/2026/01/AYDIN-KABLO-2026-FIYAT-LISTESI.pdf'),
 (N'/wp-content/uploads/2026/09/KARE-ERBI_PEMSAN-Agustos-2026.pdf'),
 (N'/wp-content/uploads/2026/01/tork_subat_2026.pdf'),
 (N'/wp-content/uploads/2026/05/Dmax-2026-Mayis.pdf'),
 (N'/wp-content/uploads/2025/06/SAPPOWER-2025-OCAK.pdf'),
 (N'/wp-content/uploads/2026/01/Specco-2026.pdf'),
 (N'/wp-content/uploads/2026/09/MADE-EYLUL-2026.pdf'),
 (N'/wp-content/uploads/2025/06/UGR-UGUR-2025.pdf'),
 (N'/wp-content/uploads/2025/06/BAYTEC-2025.pdf'),
 (N'/wp-content/uploads/2026/02/KARE-HIDROLIK-2026.pdf'),
 (N'/wp-content/uploads/2024/05/KARE-FENER.pdf'),
 (N'/wp-content/uploads/2024/05/SARI-PNO.pdf'),
 (N'/wp-content/uploads/2024/05/BANT.pdf'),
 (N'/wp-content/uploads/2026/05/Eltos-2026-Mayis.pdf'),
 (N'/wp-content/uploads/2026/01/KAYNAK-EKIPMANLARI.pdf'),
 (N'/wp-content/uploads/2026/09/Ersa-Katalog-Agustos-2026.pdf'),
 (N'/wp-content/uploads/2020/06/kare-fixomex-Haziran-2020.pdf'),
 (N'/wp-content/uploads/2025/06/ORTAKLAR-2025.pdf'),
 (N'/wp-content/uploads/2026/07/FUKAR-2026-1-40.pdf'),
 (N'/wp-content/uploads/2025/06/KARE-STILSON-2024.pdf'),
 (N'/wp-content/uploads/2026/01/meridyen_fiyat_listesi_2025-2.pdf'),
 (N'/wp-content/uploads/2026/01/sia-Abrasives-2026-Fiyat-Listesi.pdf'),
 (N'/wp-content/uploads/2025/06/SAHIN-TOOLS-2025-MAYIS.pdf'),
 (N'/wp-content/uploads/2026/01/eric-2026.pdf'),
 (N'/wp-content/uploads/2026/01/YILDIZ-Subat-2026.pdf'),
 (N'/hakkimizda/feed'),
 (N'/urun-kategori/pirinc-fittings-pnomatik/feed'),
 (N'/urun/disi-govde-milli-kamali-kopya'),
 (N'/urun/disi-uc-sari'),
 (N'/urun/erkek-govde-milli-kamali'),
 (N'/urun/erkek-uc-sari'),
 (N'/urun/hortum-govde-milli-kamali'),
 (N'/urun/hortum-uc-sari'),
 (N'/urun/ikili-dagitici-catal'),
 (N'/urun/uclu-dagitici-catal'),
 (N'/urun-kategori/genel-el-aletleri/feed'),
 (N'/urun/cirt-zimpara-tabani'),
 (N'/urun/cirt-zimparalar'),
 (N'/urun/demir-zimpara'),
 (N'/urun/kaynak-paftasi-takimi'),
 (N'/urun/metal-maket-bicagi'),
 (N'/urun/plastik-kablo-bagi'),
 (N'/urun/profesyonel-metal-maket-bicagi'),
 (N'/urun/rulo-zimpara'),
 (N'/urun/su-zimparasi-kirmizi'),
 (N'/urun/su-zimparasi-siyah'),
 (N'/urun/sunger-zimpara'),
 (N'/urun/toz-maskesi-ffp2'),
 (N'/urun-kategori/kablo-grubu/feed'),
 (N'/urun/kaynak-kablolari'),
 (N'/urun/makarali-kablolar'),
 (N'/urun/ttr-kablolar'),
 (N'/urun-kategori/kimyasal-grubu/feed'),
 (N'/urun/kare-fixomex-mdf-hizli-yapistirici-200-ml'),
 (N'/urun/kare-fixomex-mdf-hizli-yapistirici-400-ml'),
 (N'/urun/kare-fixomex-mum-silikon-cubuk-ince'),
 (N'/urun/kare-fixomex-mum-silikon-cubuk-kalin-1-2'),
 (N'/urun/kare-fixomex-poliuretan-kopuk-600-gr'),
 (N'/urun/kare-fixomex-poliuretan-kopuk-840-gr'),
 (N'/urun/kare-fixomex-poliuretan-kopuk-840-gr-tabancali'),
 (N'/urun/kare-fixomex-selulozik-tiner-1-litre'),
 (N'/urun/kare-fixomex-selulozik-tiner-galon-3-1-litre'),
 (N'/urun/kare-fixomex-selulozik-tiner-teneke-10-litre'),
 (N'/urun/kare-fixomex-silikon-280-gr'),
 (N'/urun/kare-fixomex-selulozik-tiner-1-2-litre'),
 (N'/urun/kare-fixomex-sentetik-tiner-1100-ml'),
 (N'/urun/kare-fixomex-sentetik-tiner-1800-ml'),
 (N'/urun/kare-fixomex-sentetik-tiner-250-ml'),
 (N'/urun/kare-fixomex-sentetik-tiner-500-ml'),
 (N'/urun/kare-fixomex-sentetik-tiner-teneke-10-litre'),
 (N'/urun-kategori/el-aletleri/feed'),
 (N'/urun/pprc-boru-kaynak-makinesi-hobby'),
 (N'/urun/pprc-boru-kaynak-makinesi'),
 (N'/urun-kategori/olcu-aletleri/feed'),
 (N'/urun/kumpaslar'),
 (N'/urun/serit-metreler'),
 (N'/wp-content/uploads/2026/11/KARE202643.pdf.pdf'),
 (N'/bize-ulasin/feed'),
 (N'/urun/disi-govde-milli-kamali-kopya/feed'),
 (N'/urun/disi-uc-sari/feed'),
 (N'/urun/erkek-govde-milli-kamali/feed'),
 (N'/urun/erkek-uc-sari/feed'),
 (N'/urun/hortum-govde-milli-kamali/feed'),
 (N'/urun/hortum-uc-sari/feed'),
 (N'/urun/ikili-dagitici-catal/feed'),
 (N'/urun/uclu-dagitici-catal/feed'),
 (N'/urun/cirt-zimpara-tabani/feed'),
 (N'/urun/cirt-zimparalar/feed'),
 (N'/urun/demir-zimpara/feed'),
 (N'/urun/kaynak-paftasi-takimi/feed'),
 (N'/urun/metal-maket-bicagi/feed'),
 (N'/urun/plastik-kablo-bagi/feed'),
 (N'/urun/profesyonel-metal-maket-bicagi/feed'),
 (N'/urun/rulo-zimpara/feed'),
 (N'/urun/su-zimparasi-kirmizi/feed'),
 (N'/urun/su-zimparasi-siyah/feed'),
 (N'/urun/sunger-zimpara/feed'),
 (N'/urun/toz-maskesi-ffp2/feed'),
 (N'/urun/kaynak-kablolari/feed'),
 (N'/urun/makarali-kablolar/feed'),
 (N'/urun/ttr-kablolar/feed'),
 (N'/urun/kare-fixomex-mdf-hizli-yapistirici-200-ml/feed'),
 (N'/urun/kare-fixomex-mdf-hizli-yapistirici-400-ml/feed'),
 (N'/urun/kare-fixomex-mum-silikon-cubuk-ince/feed'),
 (N'/urun/kare-fixomex-mum-silikon-cubuk-kalin-1-2/feed'),
 (N'/urun/kare-fixomex-poliuretan-kopuk-600-gr/feed'),
 (N'/urun/kare-fixomex-poliuretan-kopuk-840-gr/feed'),
 (N'/urun/kare-fixomex-poliuretan-kopuk-840-gr-tabancali/feed'),
 (N'/urun/kare-fixomex-selulozik-tiner-1-litre/feed'),
 (N'/urun/kare-fixomex-selulozik-tiner-galon-3-1-litre/feed'),
 (N'/urun/kare-fixomex-selulozik-tiner-teneke-10-litre/feed'),
 (N'/urun/kare-fixomex-silikon-280-gr/feed'),
 (N'/urun/kare-fixomex-selulozik-tiner-1-2-litre/feed'),
 (N'/urun/kare-fixomex-sentetik-tiner-1100-ml/feed'),
 (N'/urun/kare-fixomex-sentetik-tiner-1800-ml/feed'),
 (N'/urun/kare-fixomex-sentetik-tiner-250-ml/feed'),
 (N'/urun/kare-fixomex-sentetik-tiner-500-ml/feed'),
 (N'/urun/kare-fixomex-sentetik-tiner-teneke-10-litre/feed'),
 (N'/urun/pprc-boru-kaynak-makinesi-hobby/feed'),
 (N'/urun/pprc-boru-kaynak-makinesi/feed'),
 (N'/urun/kumpaslar/feed'),
 (N'/urun/serit-metreler/feed')
;

-- Eski ürün grubu sayfası → eski kategorisi
DECLARE @urunGrup TABLE (Urun nvarchar(200), Kategori nvarchar(200));
INSERT @urunGrup VALUES
 (N'disi-govde-milli-kamali-kopya', N'pirinc-fittings-pnomatik'), (N'disi-uc-sari', N'pirinc-fittings-pnomatik'),
 (N'erkek-govde-milli-kamali', N'pirinc-fittings-pnomatik'), (N'erkek-uc-sari', N'pirinc-fittings-pnomatik'),
 (N'hortum-govde-milli-kamali', N'pirinc-fittings-pnomatik'), (N'hortum-uc-sari', N'pirinc-fittings-pnomatik'),
 (N'ikili-dagitici-catal', N'pirinc-fittings-pnomatik'), (N'uclu-dagitici-catal', N'pirinc-fittings-pnomatik'),
 (N'cirt-zimpara-tabani', N'genel-el-aletleri'), (N'cirt-zimparalar', N'genel-el-aletleri'), (N'demir-zimpara', N'genel-el-aletleri'),
 (N'kaynak-paftasi-takimi', N'genel-el-aletleri'), (N'metal-maket-bicagi', N'genel-el-aletleri'), (N'plastik-kablo-bagi', N'genel-el-aletleri'),
 (N'profesyonel-metal-maket-bicagi', N'genel-el-aletleri'), (N'rulo-zimpara', N'genel-el-aletleri'), (N'su-zimparasi-kirmizi', N'genel-el-aletleri'),
 (N'su-zimparasi-siyah', N'genel-el-aletleri'), (N'sunger-zimpara', N'genel-el-aletleri'), (N'toz-maskesi-ffp2', N'genel-el-aletleri'),
 (N'kaynak-kablolari', N'kablo-grubu'), (N'makarali-kablolar', N'kablo-grubu'), (N'ttr-kablolar', N'kablo-grubu'),
 (N'pprc-boru-kaynak-makinesi-hobby', N'el-aletleri'), (N'pprc-boru-kaynak-makinesi', N'el-aletleri'),
 (N'kumpaslar', N'olcu-aletleri'), (N'serit-metreler', N'olcu-aletleri');
-- kare-fixomex-* ürünleri kimyasal grubu (aşağıda LIKE ile)

-- Kategorinin yeni adresi: vitrinde aynı adlı kategori varsa o, yoksa en yakın mevcut sayfa
DECLARE @katHedef TABLE (Slug nvarchar(200), Hedef nvarchar(400));
INSERT @katHedef
SELECT s.Slug, COALESCE(
        (SELECT TOP 1 N'/kategori/' + c.Slug FROM dbo.Categories c WHERE c.Slug = s.Slug AND c.ParentId IS NULL AND c.IsActive = 1),
        CASE s.Slug WHEN N'pirinc-fittings-pnomatik' THEN
             COALESCE((SELECT TOP 1 N'/kategori/' + c.Slug FROM dbo.Categories c WHERE c.Slug = N'baglanti-elemanlari' AND c.ParentId IS NULL), N'/urunler')
             ELSE N'/urunler' END)
FROM (VALUES (N'pirinc-fittings-pnomatik'), (N'genel-el-aletleri'), (N'kablo-grubu'), (N'kimyasal-grubu'), (N'el-aletleri'), (N'olcu-aletleri')) s(Slug);

DECLARE @hedef TABLE (Yol nvarchar(400), Hedef nvarchar(400));
INSERT @hedef
SELECT e.Yol,
    CASE
        -- WordPress beslemeleri → bağlı olduğu sayfa (aşağıda ikinci geçişte çözülür)
        WHEN e.Yol IN (N'/feed', N'/comments/feed') THEN N'/'
        WHEN e.Yol LIKE N'%/feed' THEN LEFT(e.Yol, LEN(e.Yol) - 5)
        -- PDF fiyat listeleri / kataloglar
        WHEN e.Yol LIKE N'/wp-content/%' THEN N'/kataloglar'
        WHEN e.Yol = N'/hakkimizda' THEN NULL   -- yeni sitede de /hakkimizda
        WHEN e.Yol IN (N'/bize-ulasin', N'/navigasyon') THEN N'/iletisim'
        WHEN e.Yol = N'/e-katalog' THEN N'/kataloglar'
        WHEN e.Yol = N'/hyensig-logolar' THEN N'/markalar'
        WHEN e.Yol = N'/bayiler' THEN N'/bayi-basvurusu'
        WHEN e.Yol = N'/kampanyalar' THEN N'/urunler'
        WHEN e.Yol = N'/bayi-girisi' THEN COALESCE((SELECT TOP 1 NULLIF(RTRIM(B2bUrl), N'') + N'/login' FROM dbo.SiteSettings ORDER BY Id), N'/')
        WHEN e.Yol IN (N'/urunler', N'/markalar') THEN NULL   -- yeni sitede aynı adres (yalnızca sondaki / kalkar)
        WHEN e.Yol LIKE N'/urun-kategori/%' THEN (SELECT Hedef FROM @katHedef WHERE Slug = SUBSTRING(e.Yol, 16, 200))
        WHEN e.Yol LIKE N'/urun/kare-fixomex-%' THEN (SELECT Hedef FROM @katHedef WHERE Slug = N'kimyasal-grubu')
        WHEN e.Yol LIKE N'/urun/%' THEN COALESCE((SELECT k.Hedef FROM @urunGrup g JOIN @katHedef k ON k.Slug = g.Kategori WHERE g.Urun = SUBSTRING(e.Yol, 7, 200)), N'/urunler')
        ELSE N'/'
    END
FROM @eski e;

-- Besleme hedefi başka bir eski adresse onun son hedefine bağla (zincir olmasın)
UPDATE h SET Hedef = COALESCE(p.Hedef, h.Hedef)
FROM @hedef h JOIN @hedef p ON p.Yol = h.Hedef
WHERE h.Yol LIKE N'%/feed';

INSERT dbo.UrlRedirects (OldUrl, NewUrl, StatusCode, HitCount, CreatedDate)
SELECT h.Yol, h.Hedef, 301, 0, SYSDATETIME()
FROM @hedef h
WHERE h.Hedef IS NOT NULL AND h.Hedef <> h.Yol
  AND NOT EXISTS (SELECT 1 FROM dbo.UrlRedirects r WHERE r.OldUrl = h.Yol);

SELECT Hedef, COUNT(*) AS Adet FROM @hedef GROUP BY Hedef ORDER BY Adet DESC;
GO
