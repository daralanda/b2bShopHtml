// Vitrin yönetim paneli (Skote): açılır-kapanır menü, DataTables listeleri, modalda ekle/düzenle,
// SweetAlert ile silme, Select2, TinyMCE editör, görsel yükleme, SEO sayaçları ve Google önizlemesi.
(function ($) {
    'use strict';
    var token = function () { var t = document.querySelector('input[name="__RequestVerificationToken"]'); return t ? t.value : ''; };
    var AJAX = { 'X-Requested-With': 'XMLHttpRequest' };

    // ---------- Menü (metisMenu) ve daralt/aç ----------
    $('#side-menu').metisMenu();
    $('#vertical-menu-btn').on('click', function (e) {
        e.preventDefault();
        $('body').toggleClass('sidebar-enable');
        if (window.innerWidth >= 992) $('body').toggleClass('vertical-collpsed');
    });
    if (window.Waves) Waves.init();

    // ---------- Bildirim ----------
    toastr.options = { positionClass: 'toast-top-right', timeOut: 3000, progressBar: true };
    var bildir = function (ok, mesaj) { (ok ? toastr.success : toastr.error)(mesaj || (ok ? 'İşlem tamamlandı.' : 'İşlem yapılamadı.')); };

    // İşlemden sonra sayfa yenilenir; mesaj yeni sayfada gösterilsin diye saklanır
    var yenile = function (mesaj) { try { sessionStorage.setItem('yMesaj', mesaj || ''); } catch (e) { } location.reload(); };
    try { var bm = sessionStorage.getItem('yMesaj'); if (bm) { bildir(true, bm); } sessionStorage.removeItem('yMesaj'); } catch (e) { }

    // ---------- DataTables (Türkçe) ----------
    var DT_TR = {
        sThousands: '.', sEmptyTable: 'Kayıt yok', sInfo: '_TOTAL_ kayıttan _START_ - _END_ arası', sInfoEmpty: 'Kayıt yok',
        sInfoFiltered: '(_MAX_ kayıt içinden)', sLengthMenu: '_MENU_ kayıt göster', sLoadingRecords: 'Yükleniyor...',
        sProcessing: 'İşleniyor...', sSearch: 'Ara:', sZeroRecords: 'Eşleşen kayıt bulunamadı',
        oPaginate: { sFirst: 'İlk', sLast: 'Son', sNext: '›', sPrevious: '‹' }
    };
    $.extend(true, $.fn.dataTable.defaults, {
        language: DT_TR, responsive: true, pageLength: 25, lengthMenu: [10, 25, 50, 100], order: [],
        columnDefs: [{ targets: 'no-sort', orderable: false, searchable: false }]
    });
    $('table.y-dt').DataTable();

    // Ürünler: veri JSON'dan (3000+ satır), istemci tarafında sayfalanır
    var urunTablo = $('#urunTablo');
    if (urunTablo.length) {
        var k = function (s) { return $('<div>').text(s == null ? '' : s).html(); };
        var filtre = '';
        $.fn.dataTable.ext.search.push(function (ayar, veri, i, satir) {
            if (ayar.nTable.id !== 'urunTablo' || !filtre) return true;
            return filtre === 'gizli' ? satir.gizli : filtre === 'gorselsiz' ? !satir.gorselVar : !satir.meta;
        });
        var dt = urunTablo.DataTable({
            ajax: { url: '/yonetim/urun/veri', dataSrc: 'data' }, deferRender: true,
            columns: [
                { data: 'gorsel', orderable: false, searchable: false, render: function (v) { return '<img src="' + k(v) + '" class="y-kucuk-resim" loading="lazy" alt="">'; } },
                { data: 'ad', render: function (v, t, r) { return t === 'display' ? '<a href="#" class="fw-semibold text-dark" data-modal="/yonetim/urun/' + r.id + '">' + k(v) + '</a>' : v; } },
                { data: 'kod' }, { data: 'marka' },
                { data: 'kategori', render: function (v, t, r) { return k(v) + (r.kategoriSayisi > 1 ? ' <span class="badge bg-light text-dark">+' + (r.kategoriSayisi - 1) + '</span>' : ''); } },
                { data: null, orderable: false, searchable: false, render: function (v, t, r) {
                    return (r.gizli ? '<span class="badge bg-dark">Gizli</span> ' : '') + (r.yeni ? '<span class="badge bg-danger">Yeni</span> ' : '') +
                        (r.meta ? '<span class="badge bg-success">Meta</span> ' : '') + (r.gorselVar ? '' : '<span class="badge bg-warning text-dark">Görsel yok</span>');
                } },
                { data: null, orderable: false, searchable: false, className: 'text-end text-nowrap', render: function (v, t, r) {
                    return '<a href="' + k(r.url) + '" target="_blank" class="btn btn-sm btn-soft-secondary" title="Sitede gör"><i class="bx bx-show"></i></a> ' +
                        '<button type="button" class="btn btn-sm btn-soft-primary" data-modal="/yonetim/urun/' + r.id + '" title="Düzenle"><i class="bx bx-edit"></i></button>';
                } }
            ]
        });
        $('[data-urun-filtre]').on('click', function () {
            $('[data-urun-filtre]').removeClass('active'); $(this).addClass('active');
            filtre = $(this).data('urunFiltre'); dt.draw();
        });
    }

    // ---------- Modalda ekle / düzenle ----------
    var modalEl = document.getElementById('yModal'), modal = modalEl ? new bootstrap.Modal(modalEl) : null, $icerik = $('#yModalIcerik');
    $(document).on('click', '[data-modal]', function (e) {
        e.preventDefault();
        var url = $(this).data('modal');
        fetch(url, { headers: AJAX }).then(function (r) {
            if (r.status === 403) return r.json().then(function (j) { throw j.message; });
            if (!r.ok) throw 'Form açılamadı.';
            return r.text();
        }).then(function (html) {
            editorKapat();
            $icerik.html(html);
            modal.show();
            formHazirla($icerik);
        }).catch(function (h) { Swal.fire({ icon: 'error', title: 'Açılamadı', text: typeof h === 'string' ? h : 'Form açılamadı.' }); });
    });
    if (modalEl) modalEl.addEventListener('hidden.bs.modal', function () { editorKapat(); $icerik.empty(); });

    // Modal formu fetch ile gönderilir; sunucu JSON döner { state, message }
    $(document).on('submit', 'form.ajax-form', function (e) {
        e.preventDefault();
        var form = this;
        if (window.tinymce) tinymce.triggerSave();
        if (!form.checkValidity()) { form.classList.add('was-validated'); return; }
        var btn = document.querySelector('button[form="' + form.id + '"]'), eski = btn ? btn.innerHTML : '';
        if (btn) { btn.disabled = true; btn.innerHTML = '<span class="spinner-border spinner-border-sm"></span> Kaydediliyor'; }
        var hata = $(form).closest('.modal-content, .card').find('[data-form-hata]');
        fetch(form.action, { method: 'POST', body: new FormData(form), headers: AJAX })
            .then(function (r) { return r.json(); })
            .then(function (j) {
                if (j.state) { modal && modal.hide(); yenile(j.message); }
                else { hata.text(j.message).removeClass('d-none'); hata[0] && hata[0].scrollIntoView({ block: 'nearest' }); }
            })
            .catch(function () { hata.text('Kayıt yapılamadı, bağlantıyı kontrol edin.').removeClass('d-none'); })
            .finally(function () { if (btn) { btn.disabled = false; btn.innerHTML = eski; } });
    });

    // ---------- Silme ve toplu işlemler (SweetAlert) ----------
    var postJson = function (url) {
        var fd = new FormData(); fd.append('__RequestVerificationToken', token());
        return fetch(url, { method: 'POST', body: fd, headers: AJAX }).then(function (r) { return r.json(); });
    };
    $(document).on('click', '[data-sil]', function () {
        var url = $(this).data('sil');
        Swal.fire({
            title: 'Silinsin mi?', text: 'Bu işlem geri alınamaz.', icon: 'warning', showCancelButton: true,
            confirmButtonText: 'Evet, sil', cancelButtonText: 'Vazgeç', confirmButtonColor: '#d1403f', cancelButtonColor: '#74788d',
            showLoaderOnConfirm: true, allowOutsideClick: function () { return !Swal.isLoading(); },
            preConfirm: function () { return postJson(url).catch(function () { return { state: false, message: 'Silinemedi.' }; }); }
        }).then(function (s) {
            if (!s.isConfirmed) return;
            if (s.value.state) yenile(s.value.message);
            else Swal.fire({ icon: 'error', title: 'Silinemedi', text: s.value.message });
        });
    });
    $(document).on('click', '[data-islem]', function () {
        var url = $(this).data('islem');
        Swal.fire({
            title: $(this).data('onay'), icon: 'question', showCancelButton: true, confirmButtonText: 'Evet', cancelButtonText: 'Vazgeç',
            confirmButtonColor: '#2a3042', showLoaderOnConfirm: true,
            preConfirm: function () { return postJson(url).catch(function () { return { state: false, message: 'İşlem yapılamadı.' }; }); }
        }).then(function (s) {
            if (!s.isConfirmed) return;
            if (s.value.state) yenile(s.value.message); else Swal.fire({ icon: 'error', text: s.value.message });
        });
    });

    // ---------- Form bileşenleri (modal açılınca ve tam sayfada) ----------
    function editorKapat() { if (window.tinymce) tinymce.remove(); }

    function formHazirla($kap) {
        // Select2 (çoklu kategori)
        $kap.find('select.y-select2').each(function () {
            $(this).select2({ width: '100%', placeholder: $(this).data('placeholder'), dropdownParent: $(this).closest('.modal').length ? $(this).closest('.modal') : $(document.body), language: { noResults: function () { return 'Sonuç yok'; } } });
        });
        // TinyMCE (sayfa içerikleri ve açıklamalar)
        if (window.tinymce) {
            $kap.find('textarea.y-html').each(function () {
                tinymce.init({
                    target: this, license_key: 'gpl',
                    height: 360, menubar: false, branding: false, promotion: false, convert_urls: false,
                    plugins: 'lists link image table code autoresize',
                    toolbar: 'undo redo | blocks | bold italic underline | alignleft aligncenter alignright | bullist numlist | link image table | removeformat code',
                    setup: function (ed) { ed.on('change', function () { ed.save(); }); }
                });
            });
        }
        // SEO karakter sayacı
        $kap.find('[data-sayac]').each(function () {
            var g = this, sinir = +g.getAttribute('data-sayac'), lbl = $(g).closest('div').find('.form-label')[0];
            if (!sinir || !lbl || lbl.querySelector('.y-sayac-bilgi')) return;
            var s = document.createElement('span'); s.className = 'y-sayac-bilgi text-muted'; lbl.appendChild(s);
            var gun = function () { s.textContent = g.value.length + ' / ' + sinir; s.classList.toggle('asim', g.value.length > sinir); };
            g.addEventListener('input', gun); gun();
        });
        // Google önizlemesi
        var gk = $kap.find('.y-google')[0];
        if (gk) {
            var al = function (ad) { var e = gk.closest('form').querySelector('#a_' + ad); return e ? e.value.trim() : ''; };
            var u = gk.querySelector('[data-google-url]'), adres = u.getAttribute('data-google-url') || '', ad = u.getAttribute('data-google-ad') || '';
            var ciz = function () {
                var slug = al('Slug');
                gk.querySelector('.y-google-url').textContent = location.origin + (slug && adres ? adres.replace(/[^/]+$/, slug) : adres);
                gk.querySelector('.y-google-baslik').textContent = (al('MetaTitle') || al('H1') || ad).slice(0, 70);
                gk.querySelector('.y-google-aciklama').textContent = (al('MetaDescription') || al('ShortDescription') || 'Açıklama girilmezse sayfa içeriğinden otomatik oluşturulur.').slice(0, 160);
            };
            $(gk.closest('form')).on('input', '#a_Slug, #a_MetaTitle, #a_H1, #a_MetaDescription, #a_ShortDescription', ciz);
            ciz();
        }
    }
    formHazirla($('.y-tam-sayfa'));

    // ---------- Görsel yükleme (resim alanları) ----------
    var onizle = function (girdi) {
        var img = document.querySelector('[data-onizleme="#' + girdi.id + '"]');
        if (img) { img.src = girdi.value; img.classList.toggle('d-none', !girdi.value); }
    };
    $(document).on('change', '[data-yukle]', function () {
        var girdi = document.querySelector(this.getAttribute('data-yukle')), dosya = this.files[0];
        if (!dosya) return;
        var fd = new FormData(); fd.append('dosya', dosya); fd.append('__RequestVerificationToken', token());
        fetch('/yonetim/yukle', { method: 'POST', body: fd, headers: AJAX })
            .then(function (r) { return r.json().then(function (j) { if (!r.ok) throw j.hata || j.message || 'Yüklenemedi'; return j; }); })
            .then(function (j) { girdi.value = j.url; onizle(girdi); bildir(true, 'Görsel yüklendi.'); })
            .catch(function (h) { Swal.fire({ icon: 'error', text: typeof h === 'string' ? h : 'Görsel yüklenemedi.' }); });
        this.value = '';
    });
    $(document).on('change', '.y-resim-alan input.form-control', function () { onizle(this); });

    // ---------- Rol yetki tablosu ----------
    $(document).on('change', '[data-sutun-sec]', function () {
        var kod = this.getAttribute('data-sutun-sec'), d = this.checked;
        $(this).closest('table').find('[data-sutun="' + kod + '"]').prop('checked', d).trigger('change');
    });
    $(document).on('change', '[data-sutun]', function () {
        if (this.getAttribute('data-sutun') !== 's' && this.checked) $(this).closest('tr').find('[data-sutun="s"]').prop('checked', true);
    });
})(jQuery);

// ---------- PDF → dijital katalog (Dijital Kataloglar formu) ----------
// PDF seçilince: PDF sunucuya kaydedilir, PDF.js ile her sayfa 1400px genişlikte JPEG'e çevrilip yüklenir,
// formdaki klasör / sayfa sayısı / oran / kapak / PDF adresi / başlık alanları doldurulur. Kayıt "Kaydet" ile yapılır.
(function ($) {
    'use strict';
    var PDFJS = 'https://cdn.jsdelivr.net/npm/pdfjs-dist@3.11.174/build/pdf.min.js';
    var WORKER = 'https://cdn.jsdelivr.net/npm/pdfjs-dist@3.11.174/build/pdf.worker.min.js';
    var pdfjsHazir = null;
    function pdfjsYukle() {
        if (window.pdfjsLib) return Promise.resolve();
        if (!pdfjsHazir) pdfjsHazir = new Promise(function (ok, red) {
            var s = document.createElement('script'); s.src = PDFJS; s.onload = function () { pdfjsLib.GlobalWorkerOptions.workerSrc = WORKER; ok(); };
            s.onerror = function () { red('PDF okuyucu yüklenemedi (internet bağlantısı gerekli).'); }; document.head.appendChild(s);
        });
        return pdfjsHazir;
    }
    var token = function () { var t = document.querySelector('input[name="__RequestVerificationToken"]'); return t ? t.value : ''; };
    function gonder(url, fd) {
        fd.append('__RequestVerificationToken', token());
        return fetch(url, { method: 'POST', body: fd, headers: { 'X-Requested-With': 'XMLHttpRequest' } })
            .then(function (r) { return r.json().then(function (j) { if (!r.ok || j.state === false) throw j.message || 'Yüklenemedi'; return j; }); });
    }
    function sayfaJpeg(pdf, no) {
        return pdf.getPage(no).then(function (p) {
            var v1 = p.getViewport({ scale: 1 }), vp = p.getViewport({ scale: 1400 / v1.width });
            var c = document.createElement('canvas'); c.width = Math.round(vp.width); c.height = Math.round(vp.height);
            var ctx = c.getContext('2d'); ctx.fillStyle = '#fff'; ctx.fillRect(0, 0, c.width, c.height);
            // intent 'print': çizim requestAnimationFrame beklemez; sekme arka plandayken de dönüşüm sürer
            return p.render({ canvasContext: ctx, viewport: vp, intent: 'print' }).promise.then(function () {
                return new Promise(function (ok) { c.toBlob(ok, 'image/jpeg', 0.85); });
            }).then(function (blob) { p.cleanup(); return { blob: blob, oran: v1.height / v1.width }; });
        });
    }

    $(document).on('change', '[data-pdf-katalog]', function () {
        var dosya = this.files[0], form = $(this).closest('form'), kutu = $(this).closest('.y-pdf-katalog');
        var durum = kutu.find('[data-pdf-durum]'), cubuk = kutu.find('[data-pdf-ilerleme]'), bar = cubuk.find('.progress-bar');
        this.value = '';
        if (!dosya) return;
        if (!/\.pdf$/i.test(dosya.name)) { Swal.fire({ icon: 'error', text: 'Lütfen PDF dosyası seçin.' }); return; }
        var kaydet = $('button[form="' + form.attr('id') + '"]').prop('disabled', true);
        var yaz = function (m, y) { durum.text(m); if (y != null) { cubuk.removeClass('d-none'); bar.css('width', y + '%'); } };
        var alan = function (ad, d) { var e = form.find('#a_' + ad); if (e.length) { e.val(d).trigger('change').trigger('input'); } };
        var klasor, pdfUrl, oran = 1.4142;

        yaz('PDF yükleniyor (' + (dosya.size / 1048576).toFixed(1) + ' MB)...', 2);
        var fd = new FormData(); fd.append('dosya', dosya);
        gonder('/yonetim/katalog/pdf', fd).then(function (j) {
            klasor = j.klasor; pdfUrl = j.pdf;
            yaz('PDF açılıyor...', 5);
            return pdfjsYukle().then(function () { return dosya.arrayBuffer(); }).then(function (b) { return pdfjsLib.getDocument({ data: new Uint8Array(b) }).promise; });
        }).then(function (pdf) {
            var toplam = pdf.numPages, no = 0;
            var sonraki = function () {
                no++;
                if (no > toplam) return Promise.resolve(toplam);
                yaz('Sayfa ' + no + ' / ' + toplam + ' dönüştürülüp yükleniyor...', 5 + Math.round(no / toplam * 95));
                return sayfaJpeg(pdf, no).then(function (s) {
                    if (no === 1) oran = s.oran;
                    var f = new FormData(); f.append('klasor', klasor); f.append('no', no); f.append('dosya', s.blob, 'sayfa.jpg');
                    return gonder('/yonetim/katalog/sayfa', f);
                }).then(sonraki);
            };
            return sonraki();
        }).then(function (toplam) {
            alan('PageFolder', klasor);
            alan('PageCount', toplam);
            alan('PageRatio', oran.toFixed(4).replace('.', ','));
            alan('PdfUrl', pdfUrl);
            if (!form.find('#a_CoverUrl').val()) alan('CoverUrl', klasor + '/sayfa-001.jpg');
            if (!form.find('#a_Title').val()) alan('Title', dosya.name.replace(/\.pdf$/i, '').replace(/[_-]+/g, ' '));
            yaz(toplam + ' sayfalık dijital katalog hazır. Bilgileri kontrol edip Kaydet\'e basın.', 100);
            bar.removeClass('bg-warning').addClass('bg-success');
        }).catch(function (h) {
            yaz('Dönüştürülemedi: ' + (typeof h === 'string' ? h : (h && h.message) || 'bilinmeyen hata'), null);
            Swal.fire({ icon: 'error', title: 'PDF dönüştürülemedi', text: typeof h === 'string' ? h : 'Dosyayı kontrol edip tekrar deneyin.' });
        }).finally(function () { kaydet.prop('disabled', false); });
    });
})(jQuery);
