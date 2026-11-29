/* ==========================================================================
   VITRIN-ARAMA.JS — Header ürün araması (b2b'deki HeaderSearch.js ile aynı davranış)
   - Kutu boşken (ya da 2 karakterden kısayken) son aramalar listelenir (tarayıcıda saklanır; vitrinde üyelik yok).
   - Yazdıkça ürün adı, kodu ve markada anlık arama yapılır (/api/arama).
   - Enter / arama düğmesi: arama kaydedilir ve /urunler?q=... açılır.
   - Bir ürüne tıklanınca ürün sayfası açılır.
   - Klavye: ↑ ↓ ile gezinme, Enter ile seçme, Esc ile kapatma.
   ========================================================================== */
(function ($) {
    var $form = $('#headerAramaForm');
    if (!$form.length) return;

    var $input = $('#headerAramaInput'), $panel = $('#headerAramaPanel');
    var MIN = 2, ADET = 8, ANAHTAR = 'vitrinSonAramalar';
    var zamanlayici = null, istekNo = 0;

    var kacis = function (s) { return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); };
    var terim = function () { return ($input.val() || '').trim().replace(/\s+/g, ' '); };
    var adres = function (t) { return '/urunler?q=' + encodeURIComponent(t); };

    // ---------- Son aramalar (localStorage) ----------
    function sonAramalar() { try { return JSON.parse(localStorage.getItem(ANAHTAR) || '[]'); } catch (e) { return []; } }
    function sakla(l) { try { localStorage.setItem(ANAHTAR, JSON.stringify(l.slice(0, ADET))); } catch (e) { } }
    function kaydet(t) {
        if (!t || t.length < MIN) return;
        var kucuk = t.toLocaleLowerCase('tr-TR');
        sakla([t].concat(sonAramalar().filter(function (x) { return x.toLocaleLowerCase('tr-TR') !== kucuk; })));
    }
    function sil(t) { sakla(t ? sonAramalar().filter(function (x) { return x !== t; }) : []); sonAramalariGoster(); }

    function sonAramalariGoster() {
        var l = sonAramalar();
        if (!l.length) { $panel.html('<div class="header-arama-bos">Ürün adı, kodu veya marka yazarak arayabilirsiniz.</div>'); return; }
        var html = '<div class="header-arama-baslik"><span>Son Aramalar</span><button type="button" class="btn btn-link" data-islem="temizle">Temizle</button></div>';
        l.forEach(function (t) {
            html += '<div class="header-arama-oge" role="option" data-islem="son-arama" data-terim="' + kacis(t) + '">' +
                '<i class="bx bx-history"></i><span class="header-arama-oge-metin"><span class="ad">' + kacis(t) + '</span></span>' +
                '<button type="button" class="header-arama-sil" data-islem="sil" data-terim="' + kacis(t) + '" title="Bu aramayı sil" aria-label="Bu aramayı sil">&times;</button></div>';
        });
        $panel.html(html);
    }

    // ---------- Ürün arama ----------
    function urunAra(t) {
        var no = ++istekNo;
        if (!$panel.children('.header-arama-oge[data-islem="urun"]').length) $panel.html('<div class="header-arama-bos">Aranıyor...</div>');
        $.getJSON('/api/arama', { q: t }).done(function (r) {
            if (no !== istekNo || terim() !== t) return;
            if (!r.liste || !r.liste.length) { $panel.html('<div class="header-arama-bos">"' + kacis(t) + '" için ürün bulunamadı.</div>'); return; }
            var html = '<div class="header-arama-baslik"><span>Ürünler</span><span>' + r.toplam + ' sonuç</span></div>';
            r.liste.forEach(function (p) {
                html += '<a class="header-arama-oge" role="option" data-islem="urun" href="' + kacis(p.url) + '">' +
                    '<img src="' + kacis(p.gorsel) + '" alt="" loading="lazy" onerror="this.src=\'/assets/images/urun-yok.svg\'">' +
                    '<span class="header-arama-oge-metin"><span class="ad" title="' + kacis(p.ad) + '">' + kacis(p.ad) + '</span>' +
                    '<span class="kod">' + kacis(p.kod || '') + (p.marka ? ' · ' + kacis(p.marka) : '') + '</span></span></a>';
            });
            html += '<a class="header-arama-tumu" href="' + adres(t) + '" data-islem="tumu">Tüm sonuçları gör (' + r.toplam + ')</a>';
            $panel.html(html);
        }).fail(function () { if (no === istekNo) $panel.html('<div class="header-arama-bos">Arama yapılamadı. Lütfen tekrar deneyin.</div>'); });
    }

    // ---------- Panel ----------
    function guncelle() {
        var t = terim();
        clearTimeout(zamanlayici);
        if (t.length < MIN) sonAramalariGoster();
        else zamanlayici = setTimeout(function () { urunAra(t); }, 250);
    }
    function ac() {
        if ($('body').hasClass('header-arama-acik')) return;
        $('body').addClass('header-arama-acik');
        $input.attr('aria-expanded', 'true');
        guncelle();
    }
    function kapat() {
        $('body').removeClass('header-arama-acik header-arama-mobil');
        $input.attr('aria-expanded', 'false');
        clearTimeout(zamanlayici);
    }
    function tumu(t) { if (t.length < MIN) return; kaydet(t); location.href = adres(t); }

    // ---------- Olaylar ----------
    $input.on('focus click', ac);
    $input.on('input', function () { ac(); guncelle(); });
    $form.on('submit', function (e) {
        e.preventDefault();
        var aktif = $panel.find('.header-arama-oge.aktif');
        if (aktif.length) { aktif[0].click(); return; }
        tumu(terim());
    });
    $panel.on('mousedown', function (e) { if (!$(e.target).closest('a').length) e.preventDefault(); });   // input odağını kaybetmesin
    $panel.on('click', '[data-islem]', function (e) {
        var $el = $(this), islem = $el.data('islem');
        if (islem === 'sil' || islem === 'temizle') { e.preventDefault(); e.stopPropagation(); sil(islem === 'sil' ? String($el.data('terim')) : ''); }
        else if (islem === 'son-arama') { var t = String($el.data('terim')); $input.val(t); tumu(t); }
        else if (islem === 'urun' || islem === 'tumu') kaydet(terim());
    });
    $input.on('keydown', function (e) {
        if (e.key === 'Escape') { kapat(); $input.blur(); return; }
        if (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') return;
        e.preventDefault(); ac();
        var ogeler = $panel.find('.header-arama-oge');
        if (!ogeler.length) return;
        var i = ogeler.index(ogeler.filter('.aktif'));
        i = e.key === 'ArrowDown' ? (i + 1) % ogeler.length : (i <= 0 ? ogeler.length - 1 : i - 1);
        ogeler.removeClass('aktif').eq(i).addClass('aktif')[0].scrollIntoView({ block: 'nearest' });
    });
    $(document).on('mousedown', function (e) { if (!$(e.target).closest('#headerArama, #headerAramaMobilBtn').length) kapat(); });
    $('#headerAramaPerde').on('click', kapat);
    $('#headerAramaMobilBtn').on('click', function () {
        if ($('body').hasClass('header-arama-mobil')) kapat();
        else { $('body').addClass('header-arama-mobil'); $input.trigger('focus'); }
    });
    // Ürünler listesinden gelen ?ara=1 (eski mobil arama bağlantısı) kutuyu açsın
    if (/[?&]ara=1/.test(location.search)) { $('body').addClass('header-arama-mobil'); $input.trigger('focus'); }
})(jQuery);
