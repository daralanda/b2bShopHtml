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

## Sonraki adım (planlanan)
ASP.NET Core projesi olarak b2b çözümüne eklenir, `B2b.Dal` / `B2b.Infrastructure` katmanlarını ve aynı veritabanını
**salt okunur** kullanır. Ürün, kategori, marka, slider ve içerik sayfaları b2b panelinden yönetilir.
