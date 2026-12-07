/* Vitrin paneli: Dil Yönetimi (diller, arayüz sözlüğü, ürün/kategori/marka adı çevirileri) */
(function () {
    var KAYNAK = 'tr', diller = [], sozlukListe = [], yuklendi = {};
    var token = function () { var t = document.querySelector('input[name="__RequestVerificationToken"]'); return t ? t.value : ''; };
    function kacis(s) { return $('<div>').text(s == null ? '' : s).html(); }
    function seciliDil() { return $('#dilSecimi').val(); }
    function get(url) { return $.getJSON(url); }
    function post(url, veri) {
        return $.ajax({ url: url, type: 'POST', dataType: 'json', headers: { 'RequestVerificationToken': token() },
            contentType: veri && typeof veri === 'object' ? 'application/json' : 'application/x-www-form-urlencoded', data: veri && typeof veri === 'object' ? JSON.stringify(veri) : veri })
            .fail(function (x) { toastr.error(x.status === 403 ? 'Bu işlem için yetkiniz yok.' : 'İşlem yapılamadı.'); });
    }
    function bildir(x) { x.state ? toastr.success(x.message) : toastr.warning(x.message); }

    function dilleriYukle() {
        return get('/yonetim/dil/diller').then(function (liste) {
            diller = liste || [];
            $('#dilGovde').html(diller.map(function (d) {
                var k = d.kod === KAYNAK;
                return '<tr data-kod="' + kacis(d.kod) + '"><td><b>' + kacis(d.kod) + '</b></td><td><input class="form-control form-control-sm d-ad" value="' + kacis(d.ad) + '"></td>' +
                    '<td class="text-center"><input type="checkbox" class="form-check-input d-aktif"' + (d.aktif ? ' checked' : '') + (k ? ' disabled' : '') + '></td>' +
                    '<td><input type="number" class="form-control form-control-sm d-sira" value="' + d.sira + '"></td>' +
                    '<td><button type="button" class="btn btn-sm btn-dark d-kaydet" style="color:#fbd754">Kaydet</button> ' + (k ? '' : '<button type="button" class="btn btn-sm btn-soft-danger d-sil">Sil</button>') + '</td></tr>';
            }).join(''));
            var onceki = seciliDil();
            $('#dilSecimi').html(diller.filter(function (d) { return d.kod !== KAYNAK; }).map(function (d) { return '<option value="' + kacis(d.kod) + '">' + kacis(d.ad) + ' (' + kacis(d.kod) + ')</option>'; }).join(''));
            if (onceki) $('#dilSecimi').val(onceki);
            sozluguYukle(); aktifIcerikYukle();
        });
    }
    $('#dilGovde').on('click', '.d-kaydet', function () {
        var $tr = $(this).closest('tr');
        post('/yonetim/dil/kaydet-dil', { Kod: $tr.data('kod'), Ad: $tr.find('.d-ad').val(), Aktif: $tr.find('.d-aktif').is(':checked'), Sira: parseInt($tr.find('.d-sira').val(), 10) || 0 }).then(function (x) { bildir(x); dilleriYukle(); });
    });
    $('#dilGovde').on('click', '.d-sil', function () {
        var kod = $(this).closest('tr').data('kod');
        Swal.fire({ title: 'Dil silinsin mi?', text: kod + ' dili ve tüm çevirileri silinecek (geri alınamaz).', icon: 'warning', showCancelButton: true, confirmButtonText: 'Sil', cancelButtonText: 'Vazgeç' })
            .then(function (s) { if (s.isConfirmed) post('/yonetim/dil/sil/dil', 'kod=' + encodeURIComponent(kod)).then(function (x) { bildir(x); dilleriYukle(); }); });
    });
    $('#dilEkle').on('click', function () {
        post('/yonetim/dil/kaydet-dil', { Kod: $('#yeniKod').val(), Ad: $('#yeniAd').val(), Aktif: true, Sira: diller.length }).then(function (x) { bildir(x); if (x.state) { $('#yeniKod,#yeniAd').val(''); dilleriYukle(); } });
    });
    $('#dilSecimi').on('change', function () { sozluguYukle(); aktifIcerikYukle(); });

    // ---- Arayüz sözlüğü ----
    function sozluguYukle() {
        if (!seciliDil()) { $('#sozlukGovde').empty(); return; }
        get('/yonetim/dil/ui?lang=' + encodeURIComponent(seciliDil())).then(function (l) { sozlukListe = l || []; sozlukCiz(); });
    }
    function sozlukCiz() {
        var ara = ($('#sozlukAra').val() || '').toLocaleLowerCase('tr-TR'), bos = $('#sadeceBos').is(':checked');
        var g = sozlukListe.filter(function (x) { return !(bos && x.hedef) && (!ara || (x.kaynak || '').toLocaleLowerCase('tr-TR').indexOf(ara) >= 0 || (x.hedef || '').toLocaleLowerCase('tr-TR').indexOf(ara) >= 0); });
        var bosSay = sozlukListe.filter(function (x) { return !x.hedef; }).length;
        $('#sozlukSayi').text(sozlukListe.length + ' metin, ' + bosSay + ' çevrilmemiş' + (g.length !== sozlukListe.length ? ' · ' + g.length + ' gösteriliyor' : ''));
        $('#sozlukGovde').html(g.slice(0, 500).map(function (x) {
            return '<tr data-id="' + x.id + '" data-kaynak="' + kacis(x.kaynak) + '"><td>' + kacis(x.kaynak) + '</td><td><input class="form-control form-control-sm s-hedef' + (x.hedef ? '' : ' border-warning') + '" maxlength="400" value="' + kacis(x.hedef) + '"></td>' +
                '<td><button type="button" class="btn btn-sm btn-soft-danger s-sil" title="Sil"><i class="bx bx-trash"></i></button></td></tr>';
        }).join(''));
    }
    $('#sozlukAra').on('input', sozlukCiz); $('#sadeceBos').on('change', sozlukCiz);
    $('#sozlukGovde').on('change', '.s-hedef', function () {
        var $tr = $(this).closest('tr'), $i = $(this), v = $i.val();
        post('/yonetim/dil/kaydet-ui', { Lang: seciliDil(), Source: $tr.data('kaynak'), Target: v }).then(function (x) {
            $i.toggleClass('border-warning', !v);
            var k = sozlukListe.filter(function (y) { return y.id == $tr.data('id'); })[0]; if (k) k.hedef = v;
            bildir(x);
        });
    });
    $('#sozlukGovde').on('click', '.s-sil', function () { post('/yonetim/dil/sil/ui', 'id=' + $(this).closest('tr').data('id')).then(sozluguYukle); });
    $('#sozlukEkle').on('click', function () {
        if (!seciliDil() || !$('#yeniKaynak').val().trim()) { toastr.warning('Türkçe metni yazın.'); return; }
        post('/yonetim/dil/kaydet-ui', { Lang: seciliDil(), Source: $('#yeniKaynak').val(), Target: $('#yeniHedef').val() }).then(function (x) { bildir(x); $('#yeniKaynak,#yeniHedef').val(''); sozluguYukle(); });
    });

    // ---- Ürün / kategori / marka ----
    var TURLER = { urun: '#sekUrun', kategori: '#sekKategori', marka: '#sekMarka' };
    function iskelet(tur) {
        var $p = $(TURLER[tur]); if ($p.children().length) return;
        $p.html('<div class="row g-2 mb-2"><div class="col-md-5"><input class="form-control i-ara" placeholder="Ara (ad' + (tur === 'urun' ? ' ya da kod' : '') + ')"></div><div class="col-auto"><button type="button" class="btn btn-dark i-getir" style="color:#fbd754">Listele</button></div>' +
            '<div class="col-auto text-muted small align-self-center">En fazla 200 kayıt gösterilir; aramayla daraltın.</div></div>' +
            '<div class="table-responsive" style="max-height:60vh; overflow:auto"><table class="table table-bordered table-sm align-middle"><thead class="table-light"><tr><th style="width:45%">Türkçe (kaynak)</th><th>Çeviri</th></tr></thead><tbody class="i-govde"></tbody></table></div>');
        $p.on('click', '.i-getir', function () { icerikYukle(tur); });
        $p.on('keydown', '.i-ara', function (e) { if (e.key === 'Enter') icerikYukle(tur); });
        $p.on('change', '.i-ad', function () {
            var $tr = $(this).closest('tr');
            post('/yonetim/dil/kaydet-icerik', { Lang: seciliDil(), Tur: tur, Id: $tr.data('id'), Ad: $(this).val() }).then(bildir);
        });
    }
    function icerikYukle(tur) {
        if (!seciliDil()) { toastr.warning('Önce bir dil ekleyin.'); return; }
        iskelet(tur); var $p = $(TURLER[tur]);
        get('/yonetim/dil/icerik?lang=' + encodeURIComponent(seciliDil()) + '&tur=' + tur + '&ara=' + encodeURIComponent($p.find('.i-ara').val() || '') + '&al=200').then(function (l) {
            $p.find('.i-govde').html((l || []).map(function (x) {
                return '<tr data-id="' + x.id + '"><td>' + kacis(x.kaynak) + (x.kod ? ' <span class="text-muted small">· ' + kacis(x.kod) + '</span>' : '') + '</td><td><input class="form-control form-control-sm i-ad" maxlength="400" value="' + kacis(x.ad) + '"></td></tr>';
            }).join('') || '<tr><td colspan="2" class="text-muted">Kayıt yok.</td></tr>');
            yuklendi[tur] = seciliDil();
        });
    }
    function aktifIcerikYukle() { yuklendi = {}; var tur = $('#dilSekmeler .nav-link.active').data('tur'); if (tur) icerikYukle(tur); }
    $('#dilSekmeler a[data-tur]').on('shown.bs.tab', function () { var tur = $(this).data('tur'); if (yuklendi[tur] !== seciliDil()) icerikYukle(tur); });


    // ---- Sayfa içerikleri ----
    var sayfaId = 0;
    function sayfalariYukle() {
        if (!seciliDil()) return;
        get('/yonetim/dil/sayfalar?lang=' + encodeURIComponent(seciliDil())).then(function (l) {
            $('#sayfaListe').html((l || []).map(function (p) {
                return '<a href="#" class="list-group-item list-group-item-action d-flex justify-content-between align-items-center' + (p.id === sayfaId ? ' active' : '') + '" data-id="' + p.id + '">' + kacis(p.baslik) +
                    '<span class="badge ' + (p.cevrildi ? 'bg-success' : 'bg-secondary') + '">' + (p.cevrildi ? 'Çevrildi' : 'Türkçe') + '</span></a>';
            }).join(''));
        });
    }
    function editor() { return window.tinymce && tinymce.get('sayfaIcerik'); }
    function editorKur(icerik) {
        if (!window.tinymce) { $('#sayfaIcerik').val(icerik || ''); return; }
        var e = editor();
        if (e) { e.setContent(icerik || ''); return; }
        tinymce.init({ target: document.getElementById('sayfaIcerik'), license_key: 'gpl', height: 360, menubar: false, branding: false, promotion: false, convert_urls: false,
            plugins: 'lists link image table code autoresize', toolbar: 'undo redo | blocks | bold italic underline | alignleft aligncenter alignright | bullist numlist | link image table | removeformat code',
            setup: function (ed) { ed.on('init', function () { ed.setContent(icerik || ''); }); } });
    }
    $('#sayfaListe').on('click', '.list-group-item', function (e) {
        e.preventDefault(); sayfaId = +$(this).data('id');
        $('#sayfaListe .list-group-item').removeClass('active'); $(this).addClass('active');
        get('/yonetim/dil/sayfa?lang=' + encodeURIComponent(seciliDil()) + '&id=' + sayfaId).then(function (s) {
            $('#sayfaForm').show();
            $('#sayfaKaynakBaslik').text('· ' + (s.kaynakBaslik || ''));
            $('#sayfaBaslik').val(s.baslik || ''); $('#sayfaMetaBaslik').val(s.metaBaslik || ''); $('#sayfaMetaAciklama').val(s.metaAciklama || '');
            $('#sayfaKaynak').html(s.kaynakIcerik || ''); editorKur(s.icerik);
        });
    });
    $('#sayfaKaynakGoster').on('click', function (e) { e.preventDefault(); $('#sayfaKaynak').toggle(); });
    function sayfaKaydet(bos) {
        var e = editor(), icerik = bos ? '' : (e ? e.getContent() : $('#sayfaIcerik').val());
        post('/yonetim/dil/kaydet-sayfa', { Lang: seciliDil(), Id: sayfaId, Baslik: bos ? '' : $('#sayfaBaslik').val(), Icerik: icerik, MetaBaslik: bos ? '' : $('#sayfaMetaBaslik').val(), MetaAciklama: bos ? '' : $('#sayfaMetaAciklama').val() })
            .then(function (x) { bildir(x); if (bos) { $('#sayfaBaslik,#sayfaMetaBaslik,#sayfaMetaAciklama').val(''); editorKur(''); } sayfalariYukle(); });
    }
    $('#sayfaKaydet').on('click', function () { sayfaKaydet(false); });
    $('#sayfaTemizle').on('click', function () { sayfaKaydet(true); });
    $('#dilSekmeler a[data-sayfa]').on('shown.bs.tab', sayfalariYukle);
    $('#dilSecimi').on('change', function () { sayfaId = 0; $('#sayfaForm').hide(); sayfalariYukle(); });
    $(dilleriYukle);
})();
