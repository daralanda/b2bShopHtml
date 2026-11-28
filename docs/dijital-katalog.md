# DijitalKatalog eklentisi

PDF'i sayfa sayfa çevrilen dijital kataloğa çevirir. Dosya: `assets/js/dijital-katalog.js` (sürüm 1.0.0).

- PDF yüklenir yüklenmez katalog olur; sayfalar baştan değil, **yalnızca açık sayfanın çevresinde** çizilir.
  136 sayfalık 132 MB'lık PDF yaklaşık 1 saniyede açılır.
- Masaüstünde çift sayfa (kitap), mobilde tek sayfa. Sürükleyerek, oklarla ya da klavye ok tuşlarıyla çevrilir.
- Araç çubuğu: önceki / sonraki, sayfa numarası, sayfaya git, tam ekran, PDF indir.
- Bağımlılıklar sayfada yoksa jsDelivr'dan kendisi yükler: PDF.js 3.11.174, StPageFlip 2.0.7, JSZip 3.10.1 (yalnız ZIP için).
- Stilini kendisi ekler (`.dk-*` sınıfları); ikonlar için sayfada Boxicons olmalı (temada var).

## Kurulum

```html
<div id="katalog"></div>
<script src="assets/js/dijital-katalog.js"></script>
<script>
  DijitalKatalog.olustur('#katalog', { pdf: 'assets/kataloglar/katalog.pdf', baslik: 'Ürün Kataloğu 2026' });
</script>
```

## Kaynak türleri

| Kaynak | Örnek | Ne zaman |
|---|---|---|
| PDF adresi | `pdf: 'katalog.pdf'` | Sunucudaki PDF |
| Yüklenen dosya | `pdf: input.files[0]` (File / Blob / ArrayBuffer) | Yönetici PDF seçer, anında önizler |
| Hazır sayfa resimleri | `sayfalar: { klasor: 'assets/kataloglar/kare-2026', adet: 136, oran: 1123 / 794 }` | Yayındaki büyük kataloglar (en hızlısı) |

`sayfalar` verilirse `pdf` yalnızca indirme düğmesi için kullanılır. Resim adları: `sayfa-001.jpg`, `sayfa-002.jpg` ...

## Seçenekler

| Seçenek | Varsayılan | Açıklama |
|---|---|---|
| `pdf` | `null` | PDF adresi ya da File / Blob / ArrayBuffer / Uint8Array |
| `sayfalar` | `null` | `{ klasor, adet, oran, uzanti: 'jpg', onEk: 'sayfa-', basamak: 3 }` |
| `baslik` | `''` | Araç çubuğundaki başlık |
| `indirilebilir` | `true` | `pdf` bir adresse "PDF indir" düğmesi |
| `genislik` | `1000` | PDF sayfasının resme çizilme genişliği (px) |
| `kalite` | `0.85` | JPEG kalitesi (0–1) |
| `onYukleme` | `4` | Açık sayfanın ötesinde önceden hazırlanan sayfa sayısı |
| `kapak` | `true` | İlk sayfa tek başına (kapak) |
| `ekranaSigdir` | `true` | Kitap yüksekliği görünür alana göre sınırlanır |
| `ustBosluk` | `230` | `ekranaSigdir` için başlık / menü payı (px) |
| `olaylar` | `{}` | `hazir(katalog)`, `sayfa(no, toplam)`, `hata(mesaj)` |

## İşlemler

```js
var k = DijitalKatalog.olustur('#katalog', { pdf: dosya });
k.sonraki();             // sonraki sayfa
k.onceki();              // önceki sayfa
k.sayfayaGit(25);        // 25. sayfa
k.tamEkran();            // tam ekran aç / kapat
k.resimleriIndir('kare-2026', function (no, toplam) { /* ilerleme */ });  // tüm sayfalar JPG → ZIP
k.yokEt();               // kaldır (başka PDF açmadan önce)
```

`resimleriIndir` ZIP içinde `sayfalar/sayfa-001.jpg ...` ve `katalog.json` (`adet`, `oran`) üretir.
Bu klasör sunucuya konup `sayfalar` seçeneğiyle gösterilir.

## Önerilen akış (uygulamaya geçişte)

1. Yönetici b2b panelinde PDF yükler → eklenti anında önizler (`katalog-yukle.html` gibi).
2. Sunucu PDF'i bir kez sayfa resimlerine çevirir (ya da eklentinin ZIP'i yüklenir) ve `sayfalar` bilgisini kaydeder.
3. Vitrin sitesi `sayfalar` ile gösterir; PDF yalnızca indirme için kalır.

## Sayfalar

- `kataloglar.html` — katalog listesi (kapak = ilk sayfa)
- `katalog.html?id=` — katalog görüntüleme
- `katalog-yukle.html` — PDF seç / sürükle → anında katalog + "Sayfaları İndir (ZIP)"
