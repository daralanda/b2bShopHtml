// Ortak header / menü / footer (taslakta her sayfada tekrar yazılmasın diye JS ile basılır;
// ASP.NET'e geçişte _Layout.cshtml olacak). Sayfa <body data-sayfa="..."> ile aktif menüyü belirtir.
(function () {
    var S = window.SHOP;
    var k = function (s) { return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); };
    window.kacis = k;
    var aktif = document.body.getAttribute('data-sayfa') || '';
    var a = function (ad) { return ad === aktif ? ' active' : ''; };

    var header =
        '<header id="page-topbar"><div class="navbar-header">' +
        '  <div class="d-flex align-items-center justify-content-start flex-grow-1" style="min-width:0">' +
        // Logo: b2b _Layout ile birebir aynı (koyu üst barda logo-light, 35px)
        '    <div class="navbar-brand-box">' +
        '      <a href="index.html" class="logo logo-dark"><span class="logo-sm"><img src="assets/images/logo.png" alt="" height="22"></span>' +
        '        <span class="logo-lg"><img src="assets/images/logo.png" alt="" height="17"></span></a>' +
        '      <a href="index.html" class="logo logo-light"><span class="logo-sm"><img src="assets/images/logo.png" alt="" height="35"></span>' +
        '        <span class="logo-lg"><img src="assets/images/logo.png" alt="Kare El Aletleri" height="35"></span></a>' +
        '    </div>' +
        '    <form class="shop-arama" action="urunler.html" role="search"><div class="input-group">' +
        '      <input type="search" name="q" class="form-control" placeholder="Ürün adı, kodu veya marka ara..." aria-label="Ürün ara">' +
        '      <button class="btn" type="submit" aria-label="Ara"><i class="bx bx-search-alt-2 font-size-18"></i></button></div></form>' +
        '  </div>' +
        '  <div class="d-flex align-items-center gap-2 pe-3">' +
        '    <a href="urunler.html?ara=1" class="shop-mobil-ara d-md-none" aria-label="Ürün ara"><i class="bx bx-search-alt-2"></i></a>' +
        '    <a href="' + k(S.firma.b2bAdres) + '/register" class="shop-kayit-btn" target="_blank" rel="noopener"><i class="bx bx-user-plus me-1"></i><span>Kayıt Ol</span></a>' +
        '    <a href="' + k(S.firma.b2bAdres) + '/login" class="shop-b2b-btn" target="_blank" rel="noopener"><i class="bx bx-log-in-circle me-1"></i><span>Bayi Girişi</span></a>' +
        '    <button type="button" class="btn btn-sm px-3 font-size-16 d-lg-none header-item" data-bs-toggle="collapse" data-bs-target="#topnav-menu-content" aria-label="Menü"><i class="fa fa-fw fa-bars"></i></button>' +
        '  </div>' +
        '</div></header>' +
        '<div class="topnav"><div class="container-fluid"><nav class="navbar navbar-light navbar-expand-lg topnav-menu">' +
        '  <div class="collapse navbar-collapse" id="topnav-menu-content"><ul class="navbar-nav">' +
        '    <li class="nav-item"><a class="nav-link' + a('anasayfa') + '" href="index.html"><i class="bx bx-home-circle me-2"></i>Anasayfa</a></li>' +
        '    <li class="nav-item dropdown"><a class="nav-link dropdown-toggle arrow-none' + a('kurumsal') + '" href="#" role="button" data-bs-toggle="dropdown" aria-expanded="false"><i class="bx bx-buildings me-2"></i>Kurumsal <div class="arrow-down"></div></a>' +
        '      <div class="dropdown-menu">' + S.sayfalar.filter(function (p) { return p.grup === 1; }).map(function (p) { return '<a class="dropdown-item" href="' + p.url + '">' + k(p.ad) + '</a>'; }).join('') + '</div></li>' +
        '    <li class="nav-item"><a class="nav-link' + a('urunler') + '" href="urunler.html"><i class="bx bx-package me-2"></i>Ürünler</a></li>' +
        '    <li class="nav-item"><a class="nav-link' + a('markalar') + '" href="markalar.html"><i class="bx bx-badge-check me-2"></i>Markalar</a></li>' +
        '    <li class="nav-item"><a class="nav-link' + a('katalog') + '" href="kataloglar.html"><i class="bx bx-book-open me-2"></i>Dijital Katalog</a></li>' +
        '    <li class="nav-item"><a class="nav-link' + a('iletisim') + '" href="iletisim.html"><i class="bx bx-phone me-2"></i>İletişim</a></li>' +
        '  </ul></div></nav></div></div>';

    var grup = function (no, ad) {
        return '<div class="col-12 col-sm-4 col-lg-3"><h5 class="ust-footer-baslik">' + ad + '</h5><ul class="list-unstyled ust-footer-liste">' +
            S.sayfalar.filter(function (p) { return p.grup === no; }).map(function (p) { return '<li><a href="' + p.url + '">' + k(p.ad) + '</a></li>'; }).join('') + '</ul></div>';
    };
    var footer =
        '<div class="ust-footer"><div class="container-fluid"><div class="row g-4">' +
        '  <div class="col-12 col-lg-3"><a href="index.html" class="d-inline-block mb-3"><img src="assets/images/logo.png" alt="Logo" height="34"></a>' +
        '    <div class="ust-footer-adres"><p><b>' + k(S.firma.ad) + '</b></p><p><i class="bx bx-map"></i> ' + k(S.firma.adres) + '</p>' +
        '    <p><i class="bx bx-phone"></i> ' + k(S.firma.telefon) + '</p><p><i class="bx bx-envelope"></i> ' + k(S.firma.eposta) + '</p></div></div>' +
        grup(1, 'Kurumsal') + grup(2, 'Sözleşmeler') + grup(3, 'Müşteri Hizmetleri') +
        '</div></div></div>' +
        '<div class="alt-footer"><div class="container-fluid d-flex flex-wrap justify-content-between align-items-center gap-2">' +
        '  <span>© ' + new Date().getFullYear() + ' ' + k(S.firma.ad) + '. Tüm hakları saklıdır.</span>' +
        '  <span class="sosyal"><a href="#" aria-label="Instagram"><i class="bx bxl-instagram"></i></a><a href="#" aria-label="Facebook"><i class="bx bxl-facebook-circle"></i></a><a href="#" aria-label="LinkedIn"><i class="bx bxl-linkedin-square"></i></a><a href="#" aria-label="YouTube"><i class="bx bxl-youtube"></i></a></span>' +
        '</div></div>';

    document.getElementById('shop-header').outerHTML = header;
    document.getElementById('shop-footer').outerHTML = footer;

    // Arama kutusunda mevcut aramayı göster
    var q = new URLSearchParams(location.search).get('q');
    if (q) document.querySelector('.shop-arama input').value = q;

    // Breadcrumb: anasayfa hariç her sayfada içeriğin üstünde. Bölüm data-sayfa'dan, son halka sayfa başlığından gelir;
    // başlığı sonradan belli olan sayfalar Yol([...]) ile ara halkaları ve son halkayı günceller.
    var BOLUMLER = {
        urunler: { ad: 'Ürünler', url: 'urunler.html' },
        markalar: { ad: 'Markalar', url: 'markalar.html' },
        katalog: { ad: 'Dijital Katalog', url: 'kataloglar.html' },
        kurumsal: { ad: 'Kurumsal', url: 'sayfa.html?s=hakkimizda' },
        iletisim: { ad: 'İletişim', url: 'iletisim.html' }
    };
    var kapsayici = document.querySelector('.page-content > .container-fluid');
    if (aktif !== 'anasayfa' && kapsayici) {
        var nav = document.createElement('nav');
        nav.className = 'shop-yol';
        nav.setAttribute('aria-label', 'breadcrumb');
        kapsayici.insertBefore(nav, kapsayici.firstChild);
        window.Yol = function (halkalar) {
            var bolum = BOLUMLER[aktif];
            var liste = [{ ad: 'Anasayfa', url: 'index.html' }];
            if (bolum) liste.push(bolum);
            (halkalar || []).forEach(function (h) { if (!bolum || h.ad !== bolum.ad) liste.push(h); });
            nav.innerHTML = '<ol class="breadcrumb mb-0">' + liste.map(function (h, i) {
                var son = i === liste.length - 1;
                return son ? '<li class="breadcrumb-item active" aria-current="page">' + k(h.ad) + '</li>'
                    : '<li class="breadcrumb-item"><a href="' + k(h.url) + '">' + k(h.ad) + '</a></li>';
            }).join('') + '</ol>';
        };
        var baslik = (document.title.split(' — ')[0] || '').trim();
        window.Yol(baslik && (!BOLUMLER[aktif] || BOLUMLER[aktif].ad !== baslik) ? [{ ad: baslik }] : []);
    } else {
        window.Yol = function () { };
    }
})();

// Ürün kartı (fiyat ve barkod yok)
function UrunKarti(u) {
    var kat = (window.SHOP.kategoriler.find(function (c) { return c.id === u.kategori; }) || {}).ad || '';
    return '<div class="urun-kart position-relative">' +
        (u.yeni ? '<span class="badge bg-danger etiket-yeni">Yeni</span>' : '') +
        '<button type="button" class="onizle-ikon" data-onizle="' + u.id + '" title="Hızlı önizleme" aria-label="Hızlı önizleme"><i class="bx bx-show"></i></button>' +
        '<a class="gorsel" href="urun-detay.html?id=' + u.id + '"><img class="urun-resim" src="' + kacis(u.gorsel) + '" alt="' + kacis(u.ad) + '" loading="lazy"></a>' +
        '<div class="govde"><span class="marka">' + kacis(u.marka) + ' · ' + kacis(kat) + '</span>' +
        '<a class="ad" href="urun-detay.html?id=' + u.id + '">' + kacis(u.ad) + '</a>' +
        '<span class="kod">Ürün Kodu: ' + kacis(u.kod) + '</span>' +
        '<div class="d-flex gap-2 mt-2"><button type="button" class="btn btn-sm btn-light flex-fill" data-onizle="' + u.id + '"><i class="bx bx-show"></i> Önizle</button>' +
        '<a href="urun-detay.html?id=' + u.id + '" class="btn btn-sm btn-detay flex-fill">İncele</a></div></div></div>';
}

// ---- Hızlı önizleme: ürün modalda açılır (fiyat ve barkod yok) ----
// [data-onizle="ürünId"] olan her öğe (kart, tablo satırı, benzer ürünler) modalı açar.
(function () {
    var modal = null, bsModal = null;
    function modalKur() {
        if (modal) return;
        modal = document.createElement('div');
        modal.className = 'modal fade onizle-modal';
        modal.id = 'onizleModal';
        modal.tabIndex = -1;
        modal.setAttribute('aria-labelledby', 'onizleBaslik');
        modal.setAttribute('aria-hidden', 'true');
        modal.innerHTML =
            '<div class="modal-dialog modal-xl modal-dialog-centered modal-dialog-scrollable"><div class="modal-content">' +
            '<div class="modal-header"><h5 class="modal-title" id="onizleBaslik">Ürün Önizleme</h5>' +
            '<button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Kapat"></button></div>' +
            '<div class="modal-body"><div class="row g-4" id="onizleIcerik"></div></div>' +
            '<div class="modal-footer justify-content-between">' +
            '<div class="d-flex gap-2"><button type="button" class="btn btn-light" data-onizle-yon="-1" title="Önceki ürün"><i class="bx bx-chevron-left"></i></button>' +
            '<button type="button" class="btn btn-light" data-onizle-yon="1" title="Sonraki ürün"><i class="bx bx-chevron-right"></i></button></div>' +
            '<a class="btn btn-detay px-4" id="onizleDetay" href="#">Ürün Sayfasına Git</a></div>' +
            '</div></div>';
        document.body.appendChild(modal);
        bsModal = new bootstrap.Modal(modal);
        modal.addEventListener('click', function (e) {
            var k = e.target.closest('.detay-kucuk img');
            if (k) {
                modal.querySelectorAll('.detay-kucuk img').forEach(function (x) { x.classList.remove('secili'); });
                k.classList.add('secili');
                modal.querySelector('.detay-ana-gorsel img').src = k.src;
            }
            var y = e.target.closest('[data-onizle-yon]');
            if (y) komsu(+y.getAttribute('data-onizle-yon'));
        });
        modal.addEventListener('keydown', function (e) {
            if (e.key === 'ArrowRight') komsu(1);
            if (e.key === 'ArrowLeft') komsu(-1);
        });
    }

    var siradakiler = [], aktifId = 0;
    // Önizleme oklarıyla sayfada görünen ürünler arasında gezinilir
    function komsu(yon) {
        var i = siradakiler.indexOf(aktifId);
        if (i < 0 || !siradakiler.length) return;
        ac(siradakiler[(i + yon + siradakiler.length) % siradakiler.length]);
    }

    function ac(id) {
        var S = window.SHOP;
        var u = S.urunler.find(function (x) { return x.id === id; });
        if (!u) return;
        modalKur();
        aktifId = id;
        var kat = S.kategoriler.find(function (c) { return c.id === u.kategori; }) || {};
        // Taslakta örnek görseller; uygulamada ProductImages tablosundaki görseller
        var gorseller = u.gorseller.length ? u.gorseller : [u.gorsel];
        var url = 'urun-detay.html?id=' + u.id;
        modal.querySelector('#onizleBaslik').textContent = u.ad;
        modal.querySelector('#onizleDetay').href = url;
        modal.querySelector('#onizleIcerik').innerHTML =
            '<div class="col-md-5">' +
            '  <div class="detay-ana-gorsel"><img class="urun-resim" src="' + kacis(gorseller[0]) + '" alt="' + kacis(u.ad) + '"></div>' +
            '  <div class="detay-kucuk">' + gorseller.map(function (g, i) { return '<img src="' + kacis(g) + '" alt="" class="urun-resim' + (i ? '' : ' secili') + '">'; }).join('') + '</div>' +
            '</div>' +
            '<div class="col-md-7">' +
            '  <span class="text-muted text-uppercase small">' + kacis(u.marka) + '</span>' +
            (u.yeni ? ' <span class="badge bg-danger ms-1">Yeni</span>' : '') +
            '  <h4 class="mt-1 mb-3">' + kacis(u.ad) + '</h4>' +
            '  <table class="detay-bilgi mb-3"><tbody>' +
            '    <tr><td>Ürün Kodu</td><td><b>' + kacis(u.kod) + '</b></td></tr>' +
            '    <tr><td>Marka</td><td><a href="urunler.html?m=' + encodeURIComponent(u.marka) + '">' + kacis(u.marka) + '</a></td></tr>' +
            '    <tr><td>Kategori</td><td><a href="urunler.html?k=' + kat.id + '">' + kacis(kat.ad) + '</a></td></tr>' +
            '    <tr><td>Satış Birimleri</td><td>' + kacis(S.birimMetni(u)) + '</td></tr>' +
            '  </tbody></table>' +
            '  <div class="bilgi-kutu mb-3 d-flex flex-wrap gap-2 align-items-center justify-content-between">' +
            '    <div><b>Fiyat ve stok bilgisi bayilerimize özeldir.</b></div>' +
            '    <div class="d-flex gap-2"><a href="iletisim.html" class="btn btn-sm btn-outline-dark">Bilgi Al</a>' +
            '    <a href="' + kacis(S.firma.b2bAdres) + '/login" target="_blank" rel="noopener" class="btn btn-sm btn-detay">Bayi Girişi</a></div>' +
            '  </div>' +
            '  <h6>Ürün Açıklaması</h6>' +
            '  <p class="text-muted mb-0">' + (u.aciklama ? kacis(u.aciklama) : 'Bu ürün için açıklama girilmemiş.') + '</p>' +
            '</div>';
        bsModal.show();
    }
    window.UrunOnizle = ac;

    document.addEventListener('click', function (e) {
        var b = e.target.closest('[data-onizle]');
        if (!b) return;
        e.preventDefault();
        // Sayfadaki sıra (tekrarlar ve owl kopyaları çıkarılarak) oklarla gezinmek için
        var gorulen = {};
        siradakiler = Array.prototype.map.call(document.querySelectorAll('[data-onizle]'), function (x) { return +x.getAttribute('data-onizle'); })
            .filter(function (id) { if (gorulen[id]) return false; gorulen[id] = 1; return true; });
        ac(+b.getAttribute('data-onizle'));
    });
})();

// Ürün resmi yüklenemezse "Görsel yok" görseli gösterilir
document.addEventListener('error', function (e) {
    var img = e.target;
    if (img && img.tagName === 'IMG' && img.classList.contains('urun-resim') && img.src.indexOf('urun-yok.svg') < 0) {
        img.src = window.SHOP.resimYok;
    }
}, true);

// Marka kutusu: logosu varsa logo, yoksa (ya da logo yüklenemezse) marka adı
function MarkaKutusu(m, adetGoster) {
    var url = 'urunler.html?m=' + encodeURIComponent(m.ad);
    var ic = m.logo
        ? '<img class="marka-logo" src="' + kacis(m.logo) + '" alt="' + kacis(m.ad) + '" loading="lazy" onerror="this.replaceWith(Object.assign(document.createElement(\'span\'),{className:\'marka-ad\',textContent:this.alt}))">'
        : '<span class="marka-ad">' + kacis(m.ad) + '</span>';
    return '<a class="marka-kutu flex-column" href="' + url + '" title="' + kacis(m.ad) + '">' + ic +
        (adetGoster ? '<small class="text-muted fw-normal mt-1">' + (m.adet || 0) + ' ürün</small>' : '') + '</a>';
}
