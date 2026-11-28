// Örnek veri (HTML taslak). Uygulamada bu veriler b2b veritabanından gelecek; fiyat ve barkod YOK.
window.SHOP = {
    firma: {
        ad: 'Kare El Aletleri',
        adres: 'Örnek Mah. Sanayi Cad. No:12, Ostim / Ankara',
        telefon: '0 (312) 000 00 00',
        eposta: 'info@kareelaletleri.com',
        b2bAdres: 'https://b2b.kareelaletleri.com'
    },
    // Ürün, marka ve kategori verisi assets/data/katalog.json'dan yüklenir (b2b veritabanından 1000 ürün;
    // fiyat, stok ve barkod YOK). Uygulamada bu dosyanın yerini bir API alacak. Sayfalar SHOP.hazir.then(...) ile bekler.
    kategoriler: [],
    markalar: [],
    urunler: [],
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

(function (S) {
    var IKONLAR = ['bx bx-wrench', 'bx bx-link-alt', 'bx bx-bolt-circle', 'bx bx-gas-pump', 'bx bx-droplet', 'bx bx-briefcase-alt-2'];
    S.resimYok = 'assets/images/urun-yok.svg';

    // Göreli /uploads/... adresleri b2b sunucusuna bağlanır
    function tamAdres(u) {
        if (!u) return null;
        return /^https?:\/\//i.test(u) ? u : S.firma.b2bAdres + (u.charAt(0) === '/' ? '' : '/') + u;
    }
    // "AKÜLÜ ELEKTRİKLİ" → "Akülü Elektrikli"
    function baslikHarf(s) {
        return String(s || '').toLocaleLowerCase('tr').replace(/(^|[\s\/(-])(\S)/g, function (m, a, b) { return a + b.toLocaleUpperCase('tr'); });
    }

    S.kategori = function (id) { return S.kategoriler.find(function (c) { return c.id === id; }) || { id: id, ad: '' }; };
    // Ürünün satış birimleri: "Adet, Koli (1 Koli = 20 Adet)"
    S.birimMetni = function (u) {
        if (!u.birimler || !u.birimler.length) return '-';
        return u.birimler.map(function (b) { return b.adet > 1 ? b.ad + ' (' + b.adet + ' adet)' : b.ad; }).join(', ');
    };

    S.hazir = fetch('assets/data/katalog.json')
        .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
        .then(function (v) {
            S.kategoriler = v.kategoriler.map(function (c, i) { return { id: c.id, ad: baslikHarf(c.ad), ikon: IKONLAR[i % IKONLAR.length] }; });
            // Aynı adlı markalar (ör. iki BANT kaydı) tek marka olarak gösterilir; logosu olan tercih edilir
            var markaAdi = {}, tekil = {};
            v.markalar.forEach(function (m) {
                markaAdi[m.id] = m.ad;
                var k = tekil[m.ad];
                if (!k) tekil[m.ad] = k = { ad: m.ad, sira: m.sira, logo: null, idler: [] };
                k.idler.push(m.id);
                if (!k.logo && m.logo) k.logo = tamAdres(m.logo);
            });
            S.markalar = Object.keys(tekil).map(function (a) { return tekil[a]; });
            S.urunler = v.urunler.map(function (u, i) {
                var gorseller = (u.gorseller || []).map(tamAdres).filter(Boolean);
                return {
                    id: u.id, kod: u.kod, ad: u.ad, kategori: u.kategori,
                    marka: markaAdi[u.marka] || '', aciklama: u.aciklama || '',
                    gorseller: gorseller, gorsel: gorseller[0] || S.resimYok,
                    birimler: u.birimler || [],
                    yeni: i < 12          // liste en yeniden eskiye; ilk 12 "Yeni"
                };
            });
            S.markalar.forEach(function (m) { m.adet = S.urunler.filter(function (u) { return u.marka === m.ad; }).length; });
            return S;
        })
        .catch(function (e) {
            console.error('Ürün verisi yüklenemedi', e);
            var kap = document.querySelector('.page-content > .container-fluid');
            if (kap) kap.insertAdjacentHTML('afterbegin', '<div class="alert alert-danger">Ürün verisi yüklenemedi. Sayfayı bir web sunucusu üzerinden açın (dosyayı çift tıklayarak açınca tarayıcı JSON okumaya izin vermez).</div>');
            throw e;
        });
})(window.SHOP);
