// Vitrin ortak JS: ürün önizleme modalı, görsel yedeği, ürün listesi görünüm tercihleri.
// İçerik sunucuda (Razor) üretilir; bu dosya yalnızca etkileşim ekler (SEO için içerik JS'e bağlı değildir).
(function () {
    var k = function (s) { return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); };
    var RESIM_YOK = '/assets/images/urun-yok.svg';

    // ---- Ürün resmi yüklenemezse "Görsel yok" ----
    document.addEventListener('error', function (e) {
        var img = e.target;
        if (img && img.tagName === 'IMG' && img.classList.contains('urun-resim') && img.src.indexOf('urun-yok.svg') < 0) img.src = RESIM_YOK;
    }, true);

    // ---- Hızlı önizleme: [data-onizle="ürünId"] modalda açılır, bilgi /api/urun/{id}'den gelir ----
    var modal = null, bsModal = null, siradakiler = [], aktifId = 0, bellek = {};
    function modalKur() {
        if (modal) return;
        modal = document.createElement('div');
        modal.className = 'modal fade onizle-modal';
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
            '<a class="btn btn-detay px-4" id="onizleDetay" href="#">Ürün Sayfasına Git</a></div></div></div>';
        document.body.appendChild(modal);
        bsModal = new bootstrap.Modal(modal);
        modal.addEventListener('click', function (e) {
            var kc = e.target.closest('.detay-kucuk img');
            if (kc) {
                modal.querySelectorAll('.detay-kucuk img').forEach(function (x) { x.classList.remove('secili'); });
                kc.classList.add('secili');
                modal.querySelector('.detay-ana-gorsel img').src = kc.src;
            }
            var y = e.target.closest('[data-onizle-yon]');
            if (y) komsu(+y.getAttribute('data-onizle-yon'));
        });
        modal.addEventListener('keydown', function (e) {
            if (e.key === 'ArrowRight') komsu(1);
            if (e.key === 'ArrowLeft') komsu(-1);
        });
    }
    function komsu(yon) {
        var i = siradakiler.indexOf(aktifId);
        if (i < 0 || !siradakiler.length) return;
        ac(siradakiler[(i + yon + siradakiler.length) % siradakiler.length]);
    }
    function ciz(u) {
        var g = u.gorseller && u.gorseller.length ? u.gorseller : [RESIM_YOK];
        var b2b = (window.VITRIN && VITRIN.b2b) || '';
        modal.querySelector('#onizleBaslik').textContent = u.ad;
        modal.querySelector('#onizleDetay').href = u.url;
        modal.querySelector('#onizleIcerik').innerHTML =
            '<div class="col-md-5"><div class="detay-ana-gorsel"><img class="urun-resim" src="' + k(g[0]) + '" alt="' + k(u.ad) + '"></div>' +
            (g.length > 1 ? '<div class="detay-kucuk">' + g.map(function (x, i) { return '<img src="' + k(x) + '" alt="" class="urun-resim' + (i ? '' : ' secili') + '">'; }).join('') + '</div>' : '') + '</div>' +
            '<div class="col-md-7">' +
            (u.marka ? '<a class="text-muted text-uppercase small" href="' + k(u.marka.url) + '">' + k(u.marka.ad) + '</a>' : '') +
            (u.yeni ? ' <span class="badge bg-danger ms-1">Yeni</span>' : '') +
            '<h4 class="mt-1 mb-3">' + k(u.ad) + '</h4>' +
            '<table class="detay-bilgi mb-3"><tbody><tr><td>Ürün Kodu</td><td><b>' + k(u.kod) + '</b></td></tr>' +
            (u.marka ? '<tr><td>Marka</td><td><a href="' + k(u.marka.url) + '">' + k(u.marka.ad) + '</a></td></tr>' : '') +
            (u.kategoriler && u.kategoriler.length ? '<tr><td>Kategori</td><td>' + u.kategoriler.map(function (c) { return '<a href="' + k(c.url) + '">' + k(c.ad) + '</a>'; }).join(', ') + '</td></tr>' : '') +
            '</tbody></table>' +
            '<div class="bilgi-kutu mb-3 d-flex flex-wrap gap-2 align-items-center justify-content-between"><div><b>Fiyat ve stok bilgisi bayilerimize özeldir.</b></div>' +
            '<div class="d-flex gap-2"><a href="/iletisim?urun=' + u.id + '" class="btn btn-sm btn-outline-dark" rel="nofollow">Bilgi Al</a>' +
            '<a href="' + k(b2b) + '/login" target="_blank" rel="noopener nofollow" class="btn btn-sm btn-detay">Bayi Girişi</a></div></div>' +
            '<h6>Ürün Açıklaması</h6><div class="text-muted urun-aciklama">' + (u.aciklamaHtml || 'Bu ürün için açıklama girilmemiş.') + '</div></div>';   // aciklamaHtml sunucuda temizlenir
    }
    function ac(id) {
        modalKur();
        aktifId = id;
        if (bellek[id]) { ciz(bellek[id]); bsModal.show(); return; }
        fetch('/api/urun/' + id).then(function (r) { if (!r.ok) throw r.status; return r.json(); })
            .then(function (u) { bellek[id] = u; if (aktifId === id) { ciz(u); bsModal.show(); } })
            .catch(function () { location.href = '/urunler'; });
    }
    window.UrunOnizle = ac;
    document.addEventListener('click', function (e) {
        var b = e.target.closest('[data-onizle]');
        if (!b) return;
        e.preventDefault();
        var gorulen = {};
        siradakiler = Array.prototype.map.call(document.querySelectorAll('[data-onizle]'), function (x) { return +x.getAttribute('data-onizle'); })
            .filter(function (id) { if (gorulen[id]) return false; gorulen[id] = 1; return true; });
        ac(+b.getAttribute('data-onizle'));
    });

    // ---- Ürün listesi: ızgara/tablo, satırdaki ürün sayısı, filtre sütunu (tercih tarayıcıda hatırlanır) ----
    var satir = document.getElementById('listeSatir');
    if (!satir) return;
    var oku = function (a, v) { try { return localStorage.getItem(a) || v; } catch (e) { return v; } };
    var yaz = function (a, v) { try { localStorage.setItem(a, v); } catch (e) { } };
    var izgara = document.getElementById('urunIzgara'), tablo = document.getElementById('urunTablo');

    function gorunum(tur) {
        if (!izgara || !tablo) return;
        izgara.classList.toggle('d-none', tur === 'tablo');
        tablo.classList.toggle('d-none', tur !== 'tablo');
        document.querySelectorAll('[data-gorunum]').forEach(function (b) { b.classList.toggle('active', b.dataset.gorunum === tur); });
        document.querySelectorAll('.sutun-secim').forEach(function (s) { s.classList.toggle('d-none', tur === 'tablo'); });
        yaz('shopGorunum', tur);
    }
    function sutun(n) {
        if (izgara) izgara.style.setProperty('--sutun', n);
        document.querySelectorAll('[data-sutun]').forEach(function (b) { b.classList.toggle('active', b.dataset.sutun === String(n)); });
        yaz('shopSutun', n);
    }
    function filtre(acik) {
        satir.classList.toggle('filtre-gizli', !acik);
        var b = document.getElementById('filtreAcKapa');
        b.setAttribute('aria-expanded', acik);
        b.querySelector('span').textContent = acik ? 'Filtreleri Gizle' : 'Filtreleri Göster';
        yaz('shopFiltre', acik ? '1' : '0');
    }
    gorunum(oku('shopGorunum', 'izgara'));
    sutun(oku('shopSutun', '4'));
    filtre(window.innerWidth >= 992 ? oku('shopFiltre', '1') === '1' : false);

    document.addEventListener('click', function (e) {
        var g = e.target.closest('[data-gorunum]'); if (g) gorunum(g.dataset.gorunum);
        var s = e.target.closest('[data-sutun]'); if (s) sutun(s.dataset.sutun);
        if (e.target.closest('#filtreAcKapa')) filtre(satir.classList.contains('filtre-gizli'));
    });
    document.querySelectorAll('.oto-gonder').forEach(function (s) { s.addEventListener('change', function () { this.form.submit(); }); });
    if (/[?&]ara=1/.test(location.search)) { var a = document.getElementById('listeArama'); if (a) a.focus(); }
})();
