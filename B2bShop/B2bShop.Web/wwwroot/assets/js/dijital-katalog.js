/*!
 * DijitalKatalog — PDF'i sayfa sayfa çevrilen dijital kataloğa çeviren eklenti.
 *
 * Kaynak olarak üç şey kabul eder:
 *   pdf: 'katalog.pdf'          → PDF adresi
 *   pdf: File / Blob / ArrayBuffer → kullanıcının yüklediği dosya (yüklenir yüklenmez katalog olur)
 *   sayfalar: { klasor, adet, oran, uzanti } → önceden resme çevrilmiş sayfalar (büyük kataloglar için en hızlısı)
 *
 * PDF'te sayfalar baştan değil, yalnızca açık sayfanın çevresinde çizilir; 100+ sayfalık PDF de hemen açılır.
 * Bağımlılıklar (PDF.js 3.11.174, StPageFlip 2.0.7, gerekirse JSZip 3.10.1) sayfada yoksa jsDelivr'dan yüklenir.
 *
 * Kullanım:
 *   var k = DijitalKatalog.olustur('#kap', { pdf: 'assets/katalog.pdf', baslik: 'Ürün Kataloğu' });
 *   k.sayfayaGit(10); k.sonraki(); k.onceki(); k.resimleriIndir(); k.yokEt();
 */
(function (global) {
    'use strict';

    var CDN = {
        pdfjs: '/assets/libs/pdfjs/pdf.min.js',
        worker: '/assets/libs/pdfjs/pdf.worker.min.js',
        pageflip: '/assets/libs/page-flip/page-flip.browser.js',
        jszip: '/assets/libs/jszip/jszip.min.js'
    };

    var VARSAYILAN = {
        pdf: null,              // adres | File | Blob | ArrayBuffer | Uint8Array
        sayfalar: null,         // { klasor, adet, oran, uzanti: 'jpg', onEk: 'sayfa-', basamak: 3 }
        baslik: '',
        indirilebilir: true,    // araç çubuğunda PDF indir düğmesi (pdf bir adres ise)
        genislik: 1000,         // PDF sayfasının resme çizilme genişliği (px)
        kalite: 0.85,           // JPEG kalitesi
        onYukleme: 4,           // açık sayfanın ötesinde önceden hazırlanan sayfa sayısı
        kapak: true,            // ilk sayfa tek başına (kapak) gösterilir
        ekranaSigdir: true,     // kitap yüksekliği görünür alana göre sınırlanır
        ustBosluk: 230,         // ekranaSigdir için başlık/menü payı (px)
        olaylar: {}             // { hazir(k), sayfa(no, toplam), hata(mesaj) }
    };

    // ---- yardımcılar ----
    var yuklenenler = {};
    function scriptYukle(adres) {
        if (yuklenenler[adres]) return yuklenenler[adres];
        yuklenenler[adres] = new Promise(function (coz, red) {
            var s = document.createElement('script');
            s.src = adres; s.async = true;
            s.onload = coz; s.onerror = function () { red(new Error('Yüklenemedi: ' + adres)); };
            document.head.appendChild(s);
        });
        return yuklenenler[adres];
    }
    function bagimliliklar(pdfGerekli) {
        var isler = [];
        if (!global.St) isler.push(scriptYukle(CDN.pageflip));
        if (pdfGerekli && !global.pdfjsLib) isler.push(scriptYukle(CDN.pdfjs));
        return Promise.all(isler).then(function () {
            if (pdfGerekli && global.pdfjsLib && !global.pdfjsLib.GlobalWorkerOptions.workerSrc)
                global.pdfjsLib.GlobalWorkerOptions.workerSrc = CDN.worker;
        });
    }
    function kacis(s) {
        return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
        });
    }
    function el(etiket, sinif, html) {
        var e = document.createElement(etiket);
        if (sinif) e.className = sinif;
        if (html != null) e.innerHTML = html;
        return e;
    }

    var STIL = [
        '.dk{position:relative;font-family:inherit}',
        '.dk-arac{display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:.5rem;margin-bottom:.75rem}',
        '.dk-baslik{font-size:18px;font-weight:600;margin:0}',
        '.dk-dugmeler{display:flex;align-items:center;gap:.35rem}',
        '.dk-dugmeler button,.dk-dugmeler a{width:38px;height:38px;border:0;border-radius:.375rem;background:#eff2f7;color:#343a40;display:inline-flex;align-items:center;justify-content:center;font-size:20px;cursor:pointer;text-decoration:none}',
        '.dk-dugmeler button:hover,.dk-dugmeler a:hover{background:#fbd754;color:#000}',
        '.dk-no{min-width:78px;text-align:center;font-weight:600}',
        '.dk-git{width:80px;height:34px;border:1px solid #ced4da;border-radius:.375rem;padding:0 .5rem}',
        '.dk-sahne{position:relative;background:#e9eaef;border-radius:.5rem;padding:1.5rem;min-height:480px;display:flex;align-items:center;justify-content:center;overflow:hidden}',
        '.dk-sahne:fullscreen{border-radius:0;padding:24px;height:100vh;min-height:0;background:#2a3042}',
        '.dk-kitap{width:100%;margin:0 auto}',
        '.dk-sayfa{background:#fff}',
        '.dk-sayfa img{width:100%;height:100%;object-fit:contain;display:block;background:#fff}',
        '.dk-sayfa .dk-bekle{position:absolute;inset:0;display:flex;align-items:center;justify-content:center;color:#adb5bd;font-size:13px}',
        '.dk-durum{position:absolute;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:.5rem;color:#74788d;text-align:center;padding:1rem}',
        '.dk-cubuk{width:220px;height:6px;border-radius:3px;background:#dee2e6;overflow:hidden}',
        '.dk-cubuk i{display:block;height:100%;width:0;background:#fbd754;transition:width .2s}',
        '.dk-ipucu{font-size:12px;color:#74788d;text-align:center;margin-top:.5rem}',
        '.dk-baslik{order:1}.dk-dugmeler{order:3}.dk-ara{position:relative;flex:1 1 240px;order:2;min-width:200px}',
        '.dk-ara input{display:block;width:100%;height:42px;border:1px solid #ced4da;border-radius:.375rem;padding:0 .75rem 0 2.25rem;font-size:15px;line-height:1.4}',
        '.dk-ara>i{position:absolute;left:.75rem;top:21px;transform:translateY(-50%);color:#74788d;font-size:18px}',
        '.dk-sonuc{position:absolute;left:0;right:0;top:calc(100% + 4px);max-height:360px;overflow:auto;background:#fff;border:1px solid #e3e6ec;border-radius:.5rem;box-shadow:0 .5rem 1.25rem rgba(18,38,63,.15);z-index:50;font-size:14px;line-height:1.45}',
        '.dk-sonuc button{display:block;width:100%;text-align:left;font:inherit;border:0;border-bottom:1px solid #f1f2f5;background:#fff;padding:.5rem .75rem;cursor:pointer}',
        '.dk-sonuc button:hover{background:#fff8dc}',
        '.dk-sonuc b{display:block;font-size:13px;color:#74788d;margin-bottom:2px}',
        '.dk-sonuc mark{background:#fbd754;padding:0}',
        '.dk-sonuc .dk-bilgi{padding:.6rem .75rem;color:#74788d}',
        '@media (max-width:575.98px){.dk-sahne{padding:.5rem;min-height:400px}.dk-ara input{font-size:16px}.dk-dugmeler{flex-wrap:wrap}}'
    ].join('');
    function stilEkle() {
        if (document.getElementById('dk-stil')) return;
        var s = document.createElement('style');
        s.id = 'dk-stil';
        s.textContent = STIL;
        document.head.appendChild(s);
    }

    // ---- eklenti ----
    function Katalog(kap, secenek) {
        this.kap = typeof kap === 'string' ? document.querySelector(kap) : kap;
        if (!this.kap) throw new Error('DijitalKatalog: kap bulunamadı');
        this.s = Object.assign({}, VARSAYILAN, secenek || {});
        this.s.olaylar = this.s.olaylar || {};
        this.pdf = null;
        this.toplam = 0;
        this.oran = 1.414;
        this.sayfaDivleri = [];
        this.cizilenler = {};
        this.kitap = null;
        this._klavye = null;
        stilEkle();
        this._iskelet();
        this._baslat();
    }

    Katalog.prototype._iskelet = function () {
        var s = this.s, self = this;
        this.kap.innerHTML = '';
        this.kap.classList.add('dk');
        var arac = el('div', 'dk-arac');
        arac.appendChild(el('h4', 'dk-baslik', kacis(s.baslik)));
        var d = el('div', 'dk-dugmeler');
        d.innerHTML =
            '<button type="button" data-dk="onceki" title="Önceki sayfa" aria-label="Önceki sayfa"><i class="bx bx-chevron-left"></i></button>' +
            '<span class="dk-no">-</span>' +
            '<button type="button" data-dk="sonraki" title="Sonraki sayfa" aria-label="Sonraki sayfa"><i class="bx bx-chevron-right"></i></button>' +
            '<input type="number" min="1" class="dk-git" placeholder="Sayfa" title="Sayfaya git" aria-label="Sayfaya git">' +
            '<button type="button" data-dk="tam" title="Tam ekran" aria-label="Tam ekran"><i class="bx bx-fullscreen"></i></button>' +
            (s.indirilebilir && typeof s.pdf === 'string' ? '<a data-dk="indir" title="PDF indir" aria-label="PDF indir" href="' + kacis(s.pdf) + '" download><i class="bx bx-download"></i></a>' : '');
        arac.appendChild(d);
        // Arama alanı araç çubuğunun altında tam genişlikte
        var araEl = null;
        if (typeof s.pdf === 'string') {
            araEl = el('div', 'dk-ara');
            araEl.innerHTML = '<i class="bx bx-search"></i><input type="search" placeholder="Katalogda ara..." aria-label="Katalogda ara" autocomplete="off"><div class="dk-sonuc" hidden></div>';
            arac.appendChild(araEl);
        }
        this.kap.appendChild(arac);

        this.sahne = el('div', 'dk-sahne');
        this.durum = el('div', 'dk-durum', '<div class="spinner-border text-warning" role="status"></div><div class="dk-mesaj">Katalog hazırlanıyor...</div><div class="dk-cubuk"><i></i></div>');
        this.kitapKap = el('div', 'dk-kitap');
        this.sahne.appendChild(this.durum);
        this.sahne.appendChild(this.kitapKap);
        this.kap.appendChild(this.sahne);
        this.kap.appendChild(el('div', 'dk-ipucu', 'Sayfa köşesinden sürükleyerek, oklarla ya da klavye ok tuşlarıyla sayfa çevirebilirsiniz.'));

        this.noEl = d.querySelector('.dk-no');
        d.addEventListener('click', function (e) {
            var b = e.target.closest('[data-dk]');
            if (!b) return;
            var is = b.getAttribute('data-dk');
            if (is === 'onceki') self.onceki();
            else if (is === 'sonraki') self.sonraki();
            else if (is === 'tam') self.tamEkran();
        });
        var ara = araEl && araEl.querySelector('input');
        if (ara) {
            var sonuc = araEl.querySelector('.dk-sonuc'), zaman;
            ara.addEventListener('input', function () { clearTimeout(zaman); zaman = setTimeout(function () { self._ara(ara.value, sonuc); }, 300); });
            ara.addEventListener('keydown', function (e) { if (e.key === 'Escape') { sonuc.hidden = true; ara.blur(); } e.stopPropagation(); });
            sonuc.addEventListener('click', function (e) {
                var b = e.target.closest('[data-no]'); if (!b) return;
                self.sayfayaGit(parseInt(b.getAttribute('data-no'), 10)); sonuc.hidden = true;
            });
            document.addEventListener('click', function (e) { if (!e.target.closest('.dk-ara')) sonuc.hidden = true; });
            ara.addEventListener('focus', function () { if (sonuc.innerHTML) sonuc.hidden = false; });
        }
        d.querySelector('.dk-git').addEventListener('change', function () {
            var no = parseInt(this.value, 10);
            if (no >= 1 && no <= self.toplam) self.sayfayaGit(no);
            this.value = '';
        });
    };

    // ---- katalog içinde arama: PDF metni ilk aramada bir kez çıkarılır, sayfa sayfa önbellekte tutulur ----
    function kucuk(s) { return String(s || '').toLocaleLowerCase('tr-TR'); }
    Katalog.prototype._metinler = function (ilerleme) {
        var self = this;
        if (this._metinIs) return this._metinIs;
        this._metinIs = bagimliliklar(true).then(function () {
            return self.pdf || global.pdfjsLib.getDocument(self.s.pdf).promise.then(function (p) { self.pdf = p; return p; });
        }).then(function (pdf) {
            var metin = [], zincir = Promise.resolve();
            for (var n = 1; n <= pdf.numPages; n++) (function (no) {
                zincir = zincir.then(function () {
                    return pdf.getPage(no).then(function (p) { return p.getTextContent(); }).then(function (tc) {
                        metin[no - 1] = tc.items.map(function (i) { return i.str; }).join(' ').replace(/\s+/g, ' ');
                        if (ilerleme) ilerleme(no, pdf.numPages);
                    });
                });
            })(n);
            return zincir.then(function () { return metin; });
        });
        this._metinIs.catch(function () { self._metinIs = null; });
        return this._metinIs;
    };
    Katalog.prototype._ara = function (sorgu, kutu) {
        var q = kucuk(sorgu).trim(), self = this, sira = (this._araSira = (this._araSira || 0) + 1);
        if (q.length < 2) { kutu.hidden = true; kutu.innerHTML = ''; return; }
        kutu.hidden = false;
        if (!this._metinHazir) kutu.innerHTML = '<div class="dk-bilgi">Katalog taranıyor...</div>';
        this._metinler(function (no, top) {
            if (sira === self._araSira) kutu.innerHTML = '<div class="dk-bilgi">Katalog taranıyor... %' + Math.round(no / top * 100) + '</div>';
        }).then(function (metin) {
            self._metinHazir = true;
            if (sira !== self._araSira) return;
            var html = '', adet = 0;
            metin.forEach(function (m, i) {
                var k = kucuk(m), yer = k.indexOf(q);
                if (yer < 0) return;
                var say = k.split(q).length - 1; adet += say;
                var bas = Math.max(0, yer - 40), son = Math.min(m.length, yer + q.length + 60);
                html += '<button type="button" data-no="' + (i + 1) + '"><b>Sayfa ' + (i + 1) + (say > 1 ? ' · ' + say + ' eşleşme' : '') + '</b>' +
                    (bas > 0 ? '…' : '') + kacis(m.slice(bas, yer)) + '<mark>' + kacis(m.substr(yer, q.length)) + '</mark>' + kacis(m.slice(yer + q.length, son)) + (son < m.length ? '…' : '') + '</button>';
            });
            kutu.innerHTML = html || '<div class="dk-bilgi">Sonuç bulunamadı. (Taranmış/resim PDF\'lerde metin araması yapılamaz.)</div>';
        }).catch(function () {
            if (sira === self._araSira) kutu.innerHTML = '<div class="dk-bilgi">Arama yapılamadı.</div>';
        });
    };

    Katalog.prototype._durumYaz = function (mesaj, yuzde) {
        if (!this.durum) return;
        this.durum.querySelector('.dk-mesaj').textContent = mesaj;
        if (yuzde != null) this.durum.querySelector('.dk-cubuk i').style.width = Math.max(0, Math.min(100, yuzde)) + '%';
    };

    Katalog.prototype._hata = function (mesaj) {
        if (this.durum) this.durum.innerHTML = '<i class="bx bx-error-circle" style="font-size:28px;color:#f46a6a"></i><div>' + kacis(mesaj) + '</div>';
        if (this.s.olaylar.hata) this.s.olaylar.hata(mesaj);
    };

    Katalog.prototype._baslat = function () {
        var self = this, s = this.s;
        if (!s.pdf && !s.sayfalar) { this._hata('Katalog kaynağı (pdf veya sayfalar) verilmedi.'); return; }
        bagimliliklar(!s.sayfalar).then(function () {
            if (s.sayfalar) {
                self.toplam = s.sayfalar.adet;
                self.oran = s.sayfalar.oran || 1.414;
                self._kitapKur();
                return;
            }
            self._durumYaz('PDF açılıyor...', 5);
            var kaynak = s.pdf;
            var acilis = (typeof Blob !== 'undefined' && kaynak instanceof Blob)
                ? kaynak.arrayBuffer().then(function (b) { return { data: new Uint8Array(b) }; })
                : Promise.resolve(kaynak instanceof ArrayBuffer ? { data: new Uint8Array(kaynak) } : (kaynak instanceof Uint8Array ? { data: kaynak } : kaynak));
            return acilis.then(function (k) {
                var gorev = global.pdfjsLib.getDocument(k);
                gorev.onProgress = function (p) { if (p.total) self._durumYaz('PDF açılıyor... %' + Math.round(p.loaded / p.total * 100), p.loaded / p.total * 60); };
                return gorev.promise;
            }).then(function (pdf) {
                self.pdf = pdf;
                self.toplam = pdf.numPages;
                return pdf.getPage(1).then(function (p) {
                    var v = p.getViewport({ scale: 1 });
                    self.oran = v.height / v.width;
                    self._kitapKur();
                });
            });
        }).catch(function (e) {
            self._hata(e && /Yüklenemedi/.test(e.message) ? 'Katalog görüntüleyici yüklenemedi (internet bağlantısını kontrol edin).' : 'Katalog açılamadı. Dosyanın geçerli bir PDF olduğundan emin olun.');
        });
    };

    Katalog.prototype._kitapKur = function () {
        var self = this, s = this.s;
        if (this.durum) { this.durum.remove(); this.durum = null; }
        this._boyutla();
        for (var i = 0; i < this.toplam; i++) {
            var d = el('div', 'dk-sayfa', '<span class="dk-bekle">Sayfa ' + (i + 1) + '</span>');
            this.sayfaDivleri.push(d);
        }
        var g = 500;
        this.kitap = new global.St.PageFlip(this.kitapKap, {
            width: g, height: Math.round(g * this.oran), size: 'stretch',
            minWidth: 260, maxWidth: 900, minHeight: 360, maxHeight: 1300,
            showCover: s.kapak, usePortrait: true, mobileScrollSupport: true, maxShadowOpacity: 0.4
        });
        this.kitap.loadFromHTML(this.sayfaDivleri);
        var guncelle = function () { self._sayfaDegisti(); };
        this.kitap.on('flip', guncelle);
        this.kitap.on('changeOrientation', guncelle);
        this.kitap.on('changeState', function () { self._hazirla(self.kitap.getCurrentPageIndex()); });
        this._klavye = function (e) {
            if (/input|textarea|select/i.test((e.target || {}).tagName)) return;
            if (e.key === 'ArrowLeft') self.onceki();
            if (e.key === 'ArrowRight') self.sonraki();
        };
        document.addEventListener('keydown', this._klavye);
        // Tam ekrana girip çıkınca ve pencere boyutu değişince kitap yeniden sığdırılır
        this._boyut = function () { self._boyutla(); if (self.kitap && self.kitap.update) self.kitap.update(); };
        document.addEventListener('fullscreenchange', this._boyut);
        global.addEventListener('resize', this._boyut);
        this._sayfaDegisti();
        if (s.olaylar.hazir) s.olaylar.hazir(this);
    };

    // Kitabın genişliği, yüksekliği görünür alana sığacak şekilde sınırlanır (çift sayfa = 2 x sayfa genişliği).
    // Tam ekranda sahnenin tamamı, normalde pencere yüksekliği eksi başlık payı kullanılır.
    Katalog.prototype._boyutla = function () {
        if (!this.s.ekranaSigdir) return;
        var tam = document.fullscreenElement === this.sahne;
        var cift = global.innerWidth >= 768;
        var yukseklik = tam
            ? global.innerHeight - 48                                    // sahnenin üst/alt iç boşluğu
            : Math.max(380, global.innerHeight - this.s.ustBosluk);
        this.kitapKap.style.maxWidth = Math.max(260, Math.floor(yukseklik / this.oran * (cift ? 2 : 1))) + 'px';
    };

    Katalog.prototype._sayfaDegisti = function () {
        var i = this.kitap.getCurrentPageIndex();
        // Çift sayfa görünümünde açık iki sayfa birlikte yazılır (kapak tek sayfadır)
        var cift = this.kitap.getOrientation && this.kitap.getOrientation() === 'landscape';
        var ikinci = cift && !(this.s.kapak && i === 0) && i + 2 <= this.toplam;
        this.noEl.textContent = (i + 1) + (ikinci ? '-' + (i + 2) : '') + ' / ' + this.toplam;
        this._hazirla(i);
        if (this.s.olaylar.sayfa) this.s.olaylar.sayfa(i + 1, this.toplam);
    };

    // Açık sayfanın çevresindeki sayfaları hazırla (resim adresi ver ya da PDF'ten çiz)
    Katalog.prototype._hazirla = function (merkez) {
        var bas = Math.max(0, merkez - 2), son = Math.min(this.toplam - 1, merkez + this.s.onYukleme + 1);
        for (var i = bas; i <= son; i++) this._sayfaHazirla(i);
    };

    Katalog.prototype._sayfaHazirla = function (i) {
        if (this.cizilenler[i]) return this.cizilenler[i];
        var self = this, s = this.s, div = this.sayfaDivleri[i];
        var resimKoy = function (src) {
            var img = new Image();
            img.alt = 'Sayfa ' + (i + 1);
            img.src = src;
            div.innerHTML = '';
            div.appendChild(img);
            return src;
        };
        if (s.sayfalar) {
            var sf = s.sayfalar;
            var ad = (sf.onEk || 'sayfa-') + String(i + 1).padStart(sf.basamak || 3, '0') + '.' + (sf.uzanti || 'jpg');
            this.cizilenler[i] = Promise.resolve(resimKoy(sf.klasor.replace(/\/$/, '') + '/' + ad));
        } else {
            this.cizilenler[i] = this._resimCiz(i + 1).then(resimKoy);
        }
        return this.cizilenler[i];
    };

    // PDF sayfasını JPEG (data URL) olarak çiz
    Katalog.prototype._resimCiz = function (no) {
        var s = this.s;
        return this.pdf.getPage(no).then(function (p) {
            var v1 = p.getViewport({ scale: 1 });
            var vp = p.getViewport({ scale: s.genislik / v1.width });
            var cv = document.createElement('canvas');
            cv.width = Math.round(vp.width); cv.height = Math.round(vp.height);
            var ctx = cv.getContext('2d');
            ctx.fillStyle = '#fff'; ctx.fillRect(0, 0, cv.width, cv.height);
            return p.render({ canvasContext: ctx, viewport: vp }).promise.then(function () {
                var url = cv.toDataURL('image/jpeg', s.kalite);
                p.cleanup();
                return url;
            });
        });
    };

    // ---- herkese açık işlemler ----
    Katalog.prototype.sonraki = function () { if (this.kitap) this.kitap.flipNext(); };
    Katalog.prototype.onceki = function () { if (this.kitap) this.kitap.flipPrev(); };
    Katalog.prototype.sayfayaGit = function (no) {
        if (!this.kitap) return;
        this._hazirla(no - 1);
        this.kitap.turnToPage(no - 1);
        this._sayfaDegisti();
    };
    Katalog.prototype.tamEkran = function () {
        if (document.fullscreenElement) document.exitFullscreen();
        else if (this.sahne.requestFullscreen) this.sahne.requestFullscreen();
    };

    /**
     * PDF'in tüm sayfalarını JPG'ye çevirip ZIP olarak indirir (sayfa-001.jpg ... + katalog.json).
     * Büyük kataloglar bu resimlerle (sayfalar seçeneği) çok daha hızlı açılır; sunucuya bu klasör konur.
     */
    Katalog.prototype.resimleriIndir = function (dosyaAdi, ilerleme) {
        var self = this;
        if (!this.pdf) return Promise.reject(new Error('Yalnızca PDF kaynağında kullanılabilir.'));
        var zipHazir = global.JSZip ? Promise.resolve() : scriptYukle(CDN.jszip);
        return zipHazir.then(function () {
            var zip = new global.JSZip(), zincir = Promise.resolve();
            var klasor = zip.folder('sayfalar');
            for (var n = 1; n <= self.toplam; n++) (function (no) {
                zincir = zincir.then(function () {
                    return self._resimCiz(no).then(function (url) {
                        klasor.file('sayfa-' + String(no).padStart(3, '0') + '.jpg', url.split(',')[1], { base64: true });
                        if (ilerleme) ilerleme(no, self.toplam);
                    });
                });
            })(n);
            return zincir.then(function () {
                zip.file('katalog.json', JSON.stringify({ baslik: self.s.baslik, adet: self.toplam, oran: self.oran, klasor: 'sayfalar', uzanti: 'jpg' }, null, 2));
                return zip.generateAsync({ type: 'blob' });
            }).then(function (blob) {
                var a = document.createElement('a');
                a.href = URL.createObjectURL(blob);
                a.download = (dosyaAdi || 'katalog') + '.zip';
                document.body.appendChild(a); a.click(); a.remove();
                setTimeout(function () { URL.revokeObjectURL(a.href); }, 2000);
            });
        });
    };

    Katalog.prototype.yokEt = function () {
        if (this._klavye) document.removeEventListener('keydown', this._klavye);
        if (this._boyut) { document.removeEventListener('fullscreenchange', this._boyut); global.removeEventListener('resize', this._boyut); }
        if (this.kitap && this.kitap.destroy) { try { this.kitap.destroy(); } catch (e) { } }
        if (this.pdf) { try { this.pdf.destroy(); } catch (e) { } }
        this.kap.innerHTML = '';
        this.kap.classList.remove('dk');
    };

    global.DijitalKatalog = {
        surum: '1.0.0',
        olustur: function (kap, secenek) { return new Katalog(kap, secenek); }
    };
})(window);
