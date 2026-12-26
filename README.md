# b2bShopHtml

Kare El Aletleri kurumsal vitrin sitesinin HTML taslağı. b2b paneliyle aynı tema (Skote / Bootstrap 5),
aynı renkler ve aynı header / menü / footer yapısı. **Fiyat ve barkod gösterilmez**; ürünler yalnızca vitrin amaçlıdır.

## Sayfalar
| Dosya | İçerik |
|---|---|
| `index.html` | Slider, kategoriler, yeni ürünler, markalar, bayi girişi bandı |
| `urunler.html` | Kategori / marka filtresi, arama, sıralama, ürün kartları (`?k=`, `?m=`, `?q=`) |
| `urun-detay.html` | Görsel galerisi, ürün kodu, marka, kategori, açıklama, "Bilgi Al / Bayi Girişi" (`?id=`) |
| `sayfa.html` | Kurumsal ve sözleşme sayfaları (`?s=hakkimizda` ...) |
| `iletisim.html` | İletişim bilgileri ve form |
| `markalar.html` | Marka listesi |
| `kataloglar.html` | Dijital katalog listesi (kapak = PDF'in ilk sayfası) |
| `katalog.html` | PDF → sayfa çevrilen dijital katalog (`?id=`); PDF.js + StPageFlip, tam ekran ve PDF indirme |

| `katalog-yukle.html` | PDF seç / sürükle → anında dijital katalog + sayfaları ZIP olarak indir |

**DijitalKatalog eklentisi** (`assets/js/dijital-katalog.js`): kılavuz `docs/dijital-katalog.md` ve `docs/dijital-katalog.html`.

Dijital katalog: yönetici PDF yükler (uygulamada b2b panelinden), site PDF'i sayfa sayfa resme çevirip kitap gibi
çevrilen katalog olarak gösterir. Örnek PDF: `assets/kataloglar/urun-katalogu-2026.pdf`.

## Yapı
- `assets/css/shop.css` — vitrine özel stiller (tema dosyaları b2b'den kopyalandı)
- `assets/data/katalog.json` — b2b veritabanından alınan 1000 ürün, markalar (logo) ve kategoriler; **fiyat, stok, barkod yok**
- `assets/js/data.js` — firma bilgisi, sayfalar, kataloglar ve `katalog.json` yükleyicisi (`SHOP.hazir`)
- `assets/js/shop.js` — ortak header / menü / footer ve ürün kartı (uygulamada `_Layout.cshtml`)

Ürün verisi JSON olarak okunduğu için sayfalar bir web sunucusu üzerinden açılmalıdır (çift tıklayınca tarayıcı JSON okumaya izin vermez).
Ürün resimleri ve marka logoları b2b sunucusundan (`b2b.kareelaletleri.com/uploads/...`) gelir; yüklenemeyen ürün resmi yerine "Görsel yok", logo yerine marka adı gösterilir.

## B2bShop (ASP.NET Core, .NET 10) — `B2bShop/`
b2b ile aynı katmanlı yapı:
| Proje | İçerik |
|---|---|
| `B2bShop.Plugin` | Slug (SEO adresi), HataKaydi |
| `B2bShop.Dal` | `ShopDbContext` (vitrin DB, dbKareShop) · `B2bViewContext` (b2b DB, yalnızca `vwShop*` view'leri, yazma kapalı) |
| `B2bShop.Infrastructure` | `KatalogService` (kategori/marka/ürün + SEO + çoklu kategori, bellekte 10 dk) · `IcerikService` · `FormService` |
| `B2bShop.Web` | MVC, sunucuda render; Razor `_Layout` (eski shop.js) |

Adresler: `/` · `/urunler` · `/kategori/{ana}/{alt}` · `/marka/{slug}` · `/markalar` · `/urun/{slug}` · `/sayfa/{slug}` · `/kataloglar` · `/katalog/{slug}` · `/iletisim` · `/bayi-basvurusu` · `/sitemap.xml` · `/robots.txt`

SEO: canonical, meta description, Open Graph, JSON-LD (Organization, WebSite arama, Product, BreadcrumbList), arama/filtre sayfaları noindex, yanlış ürün adresi ve `UrlRedirects` kayıtları 301, sitemap (görsellerle).

Kurulum: `Database/01_vitrin_veritabani.sql`, `03_rol_kategori_marka_sosyal.sql` ve `04_eski_site_yonlendirmeleri.sql` (eski WordPress adresleri → 301; `-I` ile) (`sqlcmd -f 65001` ile), b2b'de `Database/02_b2b_views.sql`; bağlantılar `B2bShop.Web/appsettings.Local.json` (git'e girmez): `ShopConnection`, `B2bConnection`.

## Mimari kararlar
**b2b'den ayrı** bir ASP.NET Core projesi; kendi veritabanı ve yönetim paneli vardır.
- Kategori (2 kırılım), marka, ürün ve ürün görselleri b2b veritabanından **yalnızca view ile** okunur (`docs/b2b-views.sql`); fiyat, birim, stok, KDV, barkod gelmez.
- Vitrin veritabanı: ürünün birden fazla kategorisi (`ProductCategories`), kategori/marka/ürün SEO alanları (slug, meta, canonical, noindex), 301 yönlendirmeler, içerik sayfaları, kataloglar, slider/banner, formlar.
- SEO: `/kategori/{ana}/{alt}`, `/urun/{slug}` gibi okunabilir URL, sunucuda render, sitemap.xml, robots.txt, JSON-LD.
- Şema: `docs/veritabani-semasi.xlsx`.

## Yönetim paneli — `/yonetim`
İlk açılışta kullanıcı yoksa giriş ekranı ilk yönetici hesabını oluşturur (parola PBKDF2, çerez oturumu, giriş denemesi sınırlı).
- **Yetki (b2b ile aynı yapı):** `Roles` → `RolePermissions` (görüntüle/ekle/düzenle/sil) → `SecurityObjects` (ekran = adres). Menü ve düğmeler yetkiye göre; yetkisiz işlem 403. Hazır gruplar: Yönetici (tümü), Editör (katalog, içerik, gelenler; silme yok).
- **Kategoriler / Markalar:** vitrin tablolarında (`Categories`, `Brands`). İlk açılışta b2b'den aktarılır, sonra "b2b'den kategori/marka aktar ve güncelle" ile yeniler eklenir, mevcut markaların adı/logosu/sırası ve kategorilerin adı b2b'den yenilenir (slug, açıklama, SEO ve aktiflik korunur); panelden yeni kategori (2 kırılım) ve marka eklenebilir. b2b'den gelenler silinmez, pasif yapılır.
- **Sosyal medya:** `SocialLinks`, footer'da gösterilir.
- **Ürünler (b2b'den):** slug, meta, H1, canonical, paylaşım görseli, noindex, vitrinde gizle; üründe çoklu kategori ve ana kategori, kısa açıklama, "yeni" işareti. Slug değişince eski adres otomatik 301.
- **İçerik:** slider, banner, sayfalar, dijital kataloglar (görsel yükleme: `wwwroot/uploads`, git'e girmez).
- **Gelenler:** iletişim mesajları, bayilik başvuruları. **Ayarlar:** site ayarları, 301 yönlendirmeler, kullanıcılar.
- Pano: sayılar + "b2b verisini şimdi yenile" (önbellek).
- Genel liste/form ekranı alan tanımından üretilir (`CrudController<T>` + `Views/Yonetim/Form.cshtml`).
