-- Vitrin (b2bShop) İngilizce arayüz sözlüğü başlangıç verisi. Vitrin veritabanında (dbKareShop) çalıştırılır; sonra panelde "Dil Yönetimi"nden düzenlenir (09_dil.sql'den sonra).
-- {0}, {1}: metindeki değişken kısımlar (sayı, kod vb.) — ceviri.js kalıp olarak eşleştirir.
INSERT INTO dbKareShop.dbo.UiTranslations (LanguageCode, SourceText, TargetText)
SELECT N'en', v.S, v.T FROM (VALUES
 (N'Anasayfa',N'Home'),(N'Kurumsal',N'Corporate'),(N'Ürünler',N'Products'),(N'Markalar',N'Brands'),(N'Dijital Katalog',N'Digital Catalog'),(N'İletişim',N'Contact'),
 (N'Bayi Girişi',N'Dealer Login'),(N'Kayıt Ol',N'Register'),(N'Tüm Ürünler',N'All Products'),(N'Tüm Kategoriler',N'All Categories'),(N'Kategoriler',N'Categories'),(N'Kategori',N'Category'),(N'Marka',N'Brand'),(N'Ürün',N'Product'),
 (N'Ürün adı, kodu veya marka ara...',N'Search product name, code or brand...'),(N'Ürün ara',N'Search products'),(N'Ara',N'Search'),(N'Ana menü',N'Main menu'),(N'Menü',N'Menu'),
 (N'Sözleşmeler',N'Agreements'),(N'Müşteri Hizmetleri',N'Customer Service'),(N'Bayilik Başvurusu',N'Dealer Application'),(N'Bayimiz Olun',N'Become a Dealer'),
 (N'Hakkımızda',N'About Us'),(N'Misyonumuz',N'Our Mission'),(N'Vizyonumuz',N'Our Vision'),(N'İletişim Bilgileri',N'Contact Information'),
 (N'KVKK Aydınlatma Metni',N'Privacy Notice (KVKK)'),(N'KVKK Aydınlatma ve Gizlilik Politikası',N'Privacy Notice and Privacy Policy'),(N'Mesafeli Satış Sözleşmesi',N'Distance Sales Agreement'),
 (N'Ön Bilgilendirme Formu',N'Pre-Information Form'),(N'Kargo ve Teslimat Koşulları',N'Shipping and Delivery Terms'),(N'Tüketici Hakları, Cayma ve İade Koşulları',N'Consumer Rights, Withdrawal and Returns'),
 (N'Markalarımız',N'Our Brands'),(N'Dijital Kataloglar',N'Digital Catalogs'),(N'Kataloğu Aç',N'Open Catalog'),(N'PDF İndir',N'Download PDF'),(N'Katalog ara',N'Search catalogs'),(N'Katalog ara...',N'Search catalogs...'),
 (N'Aramanıza uygun katalog bulunamadı.',N'No catalog matches your search.'),(N'Sahada güvenle kullanabileceğiniz yüzlerce ürün tek katalogda.',N'Hundreds of products you can use with confidence in the field, in a single catalog.'),
 (N'Tümünü gör',N'View all'),(N'Yeni Ürünler',N'New Products'),(N'Yeni',N'New'),(N'En yeni',N'Newest'),(N'Ürünleri İncele',N'Browse Products'),(N'İncele',N'View'),(N'Önizle',N'Preview'),(N'Hızlı önizleme',N'Quick preview'),
 (N'Filtreleri Gizle',N'Hide Filters'),(N'Filtreleri Göster',N'Show Filters'),(N'Sıralama',N'Sort'),(N'Ada göre (A-Z)',N'Name (A-Z)'),(N'Ada göre (Z-A)',N'Name (Z-A)'),(N'Ürün koduna göre',N'Product code'),
 (N'Görünüm',N'View'),(N'Izgara görünümü',N'Grid view'),(N'Tablo görünümü',N'Table view'),(N'Gösterim sayısı',N'Items per page'),(N'Satırdaki ürün sayısı',N'Products per row'),
 (N'Listede ara...',N'Search in list...'),(N'Önceki',N'Previous'),(N'Sonraki',N'Next'),(N'Ürün sayfaları',N'Product pages'),(N'Ürün Kodu',N'Product Code'),(N'Alış',N'Buy'),(N'Satış',N'Sell'),
 (N'Fiyat ve stok bilgisi için bayi girişi yapın',N'Log in as a dealer for price and stock information'),(N'Bayilerimiz güncel fiyat ve stok bilgisine B2B portalımızdan ulaşır.',N'Our dealers access current prices and stock through our B2B portal.'),
 (N'Bayi değil misiniz? Başvuru formunu doldurun, size dönüş yapalım.',N'Not a dealer yet? Fill in the application form and we will get back to you.'),
 (N'Bayimiz olarak B2B portalımızdan güncel fiyat, stok ve sipariş işlemlerine ulaşabilirsiniz. Başvurunuz onaylandığında giriş bilgileriniz iletilir.',N'As our dealer you can access current prices, stock and ordering through our B2B portal. Your login details are sent once your application is approved.'),
 (N'Başvuru Yapın',N'Apply'),(N'Başvuruyu Gönder',N'Submit Application'),(N'Gönder',N'Send'),(N'Bize Yazın',N'Write to Us'),
 (N'Ürün bilgisi, bayilik veya diğer talepleriniz için formu doldurun.',N'Fill in the form for product information, dealership or other requests.'),
 (N'Ad Soyad *',N'Full Name *'),(N'Firma Ünvanı *',N'Company Name *'),(N'Firma Adı',N'Company Name'),(N'Yetkili Ad Soyad *',N'Contact Person *'),(N'E-posta *',N'E-mail *'),(N'E-posta',N'E-mail'),(N'Telefon *',N'Phone *'),(N'Telefon',N'Phone'),
 (N'Mesajınız *',N'Your Message *'),(N'Güvenlik kodu *',N'Security code *'),(N'Görseldeki 5 karakteri yazın (büyük/küçük harf fark etmez).',N'Type the 5 characters in the image (case-insensitive).'),
 (N'Yeni güvenlik kodu',N'New security code'),(N'Yeni kod',N'New code'),(N'Kodu yazın',N'Enter the code'),(N'Adres',N'Address'),(N'İl',N'Province'),(N'İlçe',N'District'),(N'Vergi Dairesi',N'Tax Office'),(N'Vergi No',N'Tax Number'),
 (N'Döviz kurları ve sosyal medya',N'Exchange rates and social media'),
 (N'El Aletleri',N'Hand Tools'),(N'Genel El Aletleri',N'General Hand Tools'),(N'Profesyonel El Aletleri',N'Professional Hand Tools'),(N'Ölçü Aletleri',N'Measuring Tools'),(N'Kablo Grubu',N'Cable Group'),(N'Kimyasal Grubu',N'Chemicals'),
 (N'Hırdavat',N'Hardware'),(N'Akülü Elektrikli',N'Cordless Electric'),(N'Bağlantı Elemanları',N'Fasteners'),
 (N'Tüm hakları saklıdır.',N'All rights reserved.'),
 (N'{0} ürün',N'{0} products'),(N'{0} sayfa',N'{0} pages'),(N'Satırda {0} ürün',N'{0} products per row'),(N'{0} / {1} ürün',N'{0} / {1} products'),
 (N'Ürün Kodu: {0}',N'Product Code: {0}'),(N'Alış {0}, Satış {1}',N'Buy {0}, Sell {1}'),(N'{0} tarihli kur',N'Rate as of {0}'),(N'{0} PDF indir',N'Download {0} PDF'),(N'© {0} Kare El Aletleri. Tüm hakları saklıdır.',N'© {0} Kare El Aletleri. All rights reserved.')
) v(S,T)
WHERE NOT EXISTS (SELECT 1 FROM dbKareShop.dbo.UiTranslations x WHERE x.LanguageCode = N'en' AND x.SourceText = v.S);
