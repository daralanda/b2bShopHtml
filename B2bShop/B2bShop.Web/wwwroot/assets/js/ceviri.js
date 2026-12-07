/*
 * Çoklu dil (arayüz çevirisi) – tüm sayfalarda yüklenir.
 *  - Seçili dil "dil" çerezindedir (tr = kaynak dil, çeviri yapılmaz).
 *  - Sayfadaki Türkçe metin, Dil Yönetimi'ndeki sözlükte anahtar olarak aranır (boşluklar tek boşluğa indirilir);
 *    bulunamazsa Türkçe kalır. Metin düğümleri ve placeholder/title/aria-label/düğme değeri çevrilir.
 *    JS ile sonradan oluşturulan içerik de MutationObserver ile çevrilir.
 *  - Çevrilmesini istemediğiniz alan: data-nocevir özniteliği.
 *  - Yönetici tarama modu: adres çubuğuna ?ceviriTara=1 eklenirse (kapatmak için ?ceviriTara=0) gezilen sayfalardaki
 *    çevrilmemiş metinler sözlüğe boş çeviriyle eklenir; sonra Dil Yönetimi'nde doldurulur.
 *  - Üst çubuktaki #DilSecici alanına dil seçici çizilir.
 */
(function () {
    'use strict';
    var KAYNAK = 'tr';
    var ATTR = ['placeholder', 'title', 'aria-label'];
    var ATLA = { SCRIPT: 1, STYLE: 1, NOSCRIPT: 1, TEXTAREA: 1, CODE: 1, PRE: 1 };

    function cerez(ad) {
        var m = document.cookie.match(new RegExp('(?:^|; )' + ad + '=([^;]*)'));
        return m ? decodeURIComponent(m[1]) : '';
    }
    function norm(s) { return (s || '').replace(/\s+/g, ' ').trim(); }
    var dil = (cerez('dil') || KAYNAK).toLowerCase();
    document.documentElement.lang = dil;
    var sozluk = null;
    var tarama = false;
    var gorulen = {};

    // ---- tarama modu bayrağı ----
    (function () {
        var q = /[?&]ceviriTara=([01])/.exec(location.search);
        tarama = false;   // vitrinde tarama modu yok (çeviriler b2b Dil Yönetimi'nden)
    })();

    // {0}, {1} içeren sözlük anahtarları kalıp olarak eşleşir (örn. "{0} ürün" → "{0} products")
    var kaliplar = null;
    function bul(k) {
        if (!sozluk || !k) return undefined;
        if (sozluk[k]) return sozluk[k];
        if (!kaliplar) {
            kaliplar = [];
            Object.keys(sozluk).forEach(function (a) {
                if (a.indexOf('{') < 0) return;
                var re = a.replace(/[.*+?^$()|[\]\\]/g, '\\$&').replace(/\{\d+\}/g, '(.+?)');
                kaliplar.push({ re: new RegExp('^' + re + '$'), hedef: sozluk[a] });
            });
        }
        for (var i = 0; i < kaliplar.length; i++) {
            var m = kaliplar[i].re.exec(k);
            if (m) return kaliplar[i].hedef.replace(/\{(\d+)\}/g, function (_, n) { return m[+n + 1] != null ? m[+n + 1] : ''; });
        }
        return undefined;
    }

    function atlanir(el) {
        for (; el && el.nodeType === 1; el = el.parentNode) {
            if (ATLA[el.tagName] || el.hasAttribute('data-nocevir') || el.isContentEditable) return true;
        }
        return false;
    }

    function metinCevir(dugum) {
        var ham = dugum.nodeValue;
        if (!ham || dugum.__cev === ham) return;
        var anahtar = norm(ham);
        if (!anahtar || !/\S/.test(anahtar)) return;
        var hedef = bul(anahtar);
        if (hedef) {
            var bas = ham.match(/^\s*/)[0], son = ham.match(/\s*$/)[0];
            dugum.__cev = bas + hedef + son;
            dugum.nodeValue = dugum.__cev;
        } else if (tarama) gorulen[anahtar] = 1;
    }

    function ozellikCevir(el) {
        for (var i = 0; i < ATTR.length; i++) {
            var v = el.getAttribute && el.getAttribute(ATTR[i]);
            if (!v) continue;
            var k = norm(v), h = bul(k);
            if (h) el.setAttribute(ATTR[i], h); else if (tarama && k) gorulen[k] = 1;
        }
        if (el.tagName === 'INPUT' && /^(button|submit|reset)$/i.test(el.type) && el.value) {
            var kv = norm(el.value), hv = bul(kv);
            if (hv) el.value = hv; else if (tarama && kv) gorulen[kv] = 1;
        }
    }

    function gez(kok) {
        if (!kok) return;
        if (kok.nodeType === 3) { if (!atlanir(kok.parentNode)) metinCevir(kok); return; }
        if (kok.nodeType !== 1 || atlanir(kok)) return;
        ozellikCevir(kok);
        var w = document.createTreeWalker(kok, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT, {
            acceptNode: function (n) {
                if (n.nodeType === 1 && (ATLA[n.tagName] || n.hasAttribute('data-nocevir'))) return NodeFilter.FILTER_REJECT;
                return NodeFilter.FILTER_ACCEPT;
            }
        });
        var n;
        while ((n = w.nextNode())) {
            if (n.nodeType === 3) metinCevir(n); else ozellikCevir(n);
        }
    }

    function izle() {
        new MutationObserver(function (liste) {
            for (var i = 0; i < liste.length; i++) {
                var m = liste[i];
                if (m.type === 'characterData') { if (!atlanir(m.target.parentNode)) metinCevir(m.target); }
                else if (m.type === 'attributes') { if (!atlanir(m.target)) ozellikCevir(m.target); }
                else for (var j = 0; j < m.addedNodes.length; j++) gez(m.addedNodes[j]);
            }
        }).observe(document.documentElement, {
            childList: true, subtree: true, characterData: true,
            attributes: true, attributeFilter: ATTR
        });
    }

    function sozlukYukle(bitti) {
        var anahtar = 'ceviri.' + dil;
        try {
            var kayit = JSON.parse(sessionStorage.getItem(anahtar) || 'null');
            if (kayit) { sozluk = kayit; bitti(); return; }
        } catch (e) { }
        fetch('/api/LanguageApi/Dictionary?lang=' + encodeURIComponent(dil), )
            .then(function (r) { return r.json(); })
            .then(function (x) {
                sozluk = x && x.Items || {};
                try { sessionStorage.setItem(anahtar, JSON.stringify(sozluk)); } catch (e) { }
            })
            .catch(function () { sozluk = {}; })
            .then(bitti);
    }

    function taramaGonder() {
        var liste = Object.keys(gorulen).filter(function (k) { return k.length >= 2 && k.length <= 200 && /[A-Za-zÇĞİÖŞÜçğıöşü]/.test(k); });
        if (!liste.length) return;
        gorulen = {};
        fetch('/api/LanguageApi/UiScan', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ Lang: dil, Texts: liste })
        }).then(function (r) { return r.ok ? r.json() : null; }).then(function (x) {
            if (x && x.Added > 0 && window.toastr) toastr.info(x.Added + ' yeni metin sözlüğe eklendi (' + dil.toUpperCase() + ').');
            if (x && x.Added > 0) try { sessionStorage.removeItem('ceviri.' + dil); } catch (e) { }
        }).catch(function () { });
    }

    // ---- dil seçici ----
    window.DilSec = function (kod) {
        fetch('/api/LanguageApi/SetLanguage?lang=' + encodeURIComponent(kod), { method: 'POST' })
            .then(function (r) { return r.json(); })
            .then(function (x) {
                if (x && x.State) { try { sessionStorage.clear(); } catch (e) { } location.reload(); }
            });
    };

    function seciciCiz() {
        var kap = document.getElementById('DilSecici');
        if (!kap) return;
        fetch('/api/LanguageApi/Active', )
            .then(function (r) { return r.json(); })
            .then(function (x) {
                var liste = (x && x.List) || [];
                if (liste.length < 2) return;   // tek dil varsa seçici gösterilmez
                var aktif = liste.filter(function (d) { return d.LanguageCode === dil; })[0] || liste[0];
                var html = '<button type="button" class="btn header-item waves-effect" data-bs-toggle="dropdown" aria-expanded="false" data-nocevir title="Dil / Language">' +
                    '<i class="bx bx-globe font-size-20 align-middle"></i> <span class="ms-1">' + $('<div>').text(aktif.LanguageName).html() +'</span></button>' +
                    '<div class="dropdown-menu dropdown-menu-end" data-nocevir>';
                liste.forEach(function (d) {
                    var ad = $('<div>').text(d.LanguageName).html();
                    html += '<a class="dropdown-item' + (d.LanguageCode === dil ? ' active' : '') + '" href="#" data-dil="' + d.LanguageCode + '">' + ad + '</a>';
                });
                kap.innerHTML = html + '</div>';
                kap.style.display = '';
                kap.addEventListener('click', function (e) {
                    var a = e.target.closest('[data-dil]');
                    if (!a) return;
                    e.preventDefault();
                    DilSec(a.getAttribute('data-dil'));
                });
            }).catch(function () { });
    }

    function basla() {
        seciciCiz();
        if (dil === KAYNAK && !tarama) return;
        if (dil === KAYNAK) return;   // kaynak dilde tarama anlamsız
        sozlukYukle(function () {
            gez(document.body);
            izle();
            if (tarama) { setTimeout(taramaGonder, 2500); setTimeout(taramaGonder, 7000); }
        });
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', basla); else basla();
})();
