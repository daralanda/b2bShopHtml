// Örnek veri (HTML taslak). Uygulamada bu veriler b2b veritabanından gelecek; fiyat ve barkod YOK.
window.SHOP = {
    firma: {
        ad: 'Kare El Aletleri',
        adres: 'Örnek Mah. Sanayi Cad. No:12, Ostim / Ankara',
        telefon: '0 (312) 000 00 00',
        eposta: 'info@kareelaletleri.com',
        b2bAdres: 'https://b2b.kareelaletleri.com'
    },
    kategoriler: [
        { id: 1, ad: 'Hırdavat', ikon: 'bx bx-wrench' },
        { id: 2, ad: 'Bağlantı Elemanları', ikon: 'bx bx-link-alt' },
        { id: 3, ad: 'Akülü / Elektrikli', ikon: 'bx bx-bolt-circle' },
        { id: 4, ad: 'Doğalgaz', ikon: 'bx bx-gas-pump' },
        { id: 5, ad: 'Yağlama Ekipmanları', ikon: 'bx bx-droplet' },
        { id: 6, ad: 'El Aletleri', ikon: 'bx bx-briefcase-alt-2' }
    ],
    markalar: ['KARE', 'FUKAR', 'SARI', 'BANT', 'SPECCO', 'UGR', 'MADE', 'ERSA', 'AYDIN'],
    urunler: [
        { id: 1, kod: 'FKR-1000', ad: 'FUKAR El Yağdanlığı 1000 CC (Maxi)', marka: 'FUKAR', kategori: 5, gorsel: 'img-1.png', yeni: true },
        { id: 2, kod: 'FKR-0500', ad: 'FUKAR El Yağdanlığı 500 CC (Büyük)', marka: 'FUKAR', kategori: 5, gorsel: 'img-2.png', yeni: true },
        { id: 3, kod: 'FKR-0350', ad: 'FUKAR El Yağdanlığı 350 CC (Orta)', marka: 'FUKAR', kategori: 5, gorsel: 'img-3.png' },
        { id: 4, kod: 'FRM-500', ad: 'FORMAK Gres Pompası 500 CC', marka: 'MADE', kategori: 5, gorsel: 'img-4.png', yeni: true },
        { id: 5, kod: 'FKR-H50', ad: 'FUKAR Gres Yağ Pompası Hortumu 50 cm (3/16-R1)', marka: 'FUKAR', kategori: 5, gorsel: 'img-5.png' },
        { id: 6, kod: 'KR-PNS-01', ad: 'KARE Kombine Pense 8"', marka: 'KARE', kategori: 6, gorsel: 'img-6.png' },
        { id: 7, kod: 'SR-TRN-10', ad: 'SARI Tornavida Seti 10 Parça', marka: 'SARI', kategori: 6, gorsel: 'img-7.png', yeni: true },
        { id: 8, kod: 'BNT-IZ-19', ad: 'BANT İzole Bant 19 mm x 10 m', marka: 'BANT', kategori: 1, gorsel: 'img-8.png' },
        { id: 9, kod: 'SPC-DB-08', ad: 'SPECCO Dübel 8 mm (100 Adet)', marka: 'SPECCO', kategori: 2, gorsel: 'img-1.png' },
        { id: 10, kod: 'UGR-VD-M8', ad: 'UGR Altıgen Başlı Cıvata M8x40', marka: 'UGR', kategori: 2, gorsel: 'img-2.png' },
        { id: 11, kod: 'ERS-DG-12', ad: 'ERSA Doğalgaz Vanası 1/2"', marka: 'ERSA', kategori: 4, gorsel: 'img-3.png' },
        { id: 12, kod: 'AYD-MK-04', ad: 'AYDIN 4\'lü Monofaze Plastik Makara', marka: 'AYDIN', kategori: 3, gorsel: 'img-4.png' }
    ],
    // Dijital kataloglar: yönetici PDF yükler, site sayfa sayfa çevrilen katalog olarak gösterir (PDF.js + StPageFlip)
    kataloglar: [
        // KARE202643.pdf (136 sayfa, 132 MB) yüklemede bir kez sayfa sayfa JPG'ye çevrildi; site resimleri gösterir
        { id: 1, ad: 'KARE Ürün Kataloğu 2026', aciklama: '136 sayfa · tüm ürün gruplarımız', tarih: '28.11.2026',
          pdf: 'KARE202643.pdf', sayfalar: { klasor: 'assets/kataloglar/kare-2026', adet: 136, oran: 1123 / 794 } },
        // Küçük PDF'ler doğrudan tarayıcıda (PDF.js) sayfalara çevrilebilir
        { id: 2, ad: 'Örnek Katalog (PDF)', aciklama: 'Doğrudan PDF\'ten açılan örnek', pdf: 'assets/kataloglar/urun-katalogu-2026.pdf', tarih: '28.11.2026' }
    ],
    // Footer / kurumsal sayfalar (b2b'deki Tanımlamalar → Sayfalar ile aynı gruplar)
    sayfalar: [
        { url: 'sayfa.html?s=hakkimizda', ad: 'Hakkımızda', grup: 1 },
        { url: 'sayfa.html?s=misyonumuz', ad: 'Misyonumuz', grup: 1 },
        { url: 'sayfa.html?s=vizyonumuz', ad: 'Vizyonumuz', grup: 1 },
        { url: 'iletisim.html', ad: 'İletişim', grup: 1 },
        { url: 'sayfa.html?s=on-bilgilendirme-formu', ad: 'Ön Bilgilendirme Formu', grup: 2 },
        { url: 'sayfa.html?s=mesafeli-satis-sozlesmesi', ad: 'Mesafeli Satış Sözleşmesi', grup: 2 },
        { url: 'sayfa.html?s=kvkk', ad: 'KVKK Aydınlatma ve Gizlilik Politikası', grup: 2 },
        { url: 'sayfa.html?s=cayma-ve-iade-kosullari', ad: 'Tüketici Hakları, Cayma ve İade Koşulları', grup: 3 },
        { url: 'sayfa.html?s=kargo-ve-teslimat-kosullari', ad: 'Kargo ve Teslimat Koşulları', grup: 3 },
        { url: 'sayfa.html?s=urun-iade-talebi', ad: 'Ürün İade Talebi', grup: 3 }
    ]
};
