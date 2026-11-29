using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.ResponseDto;

namespace B2bShop.Web.Models
{
    /// <summary>Her sayfanın SEO bilgisi; _Layout başlık, meta, canonical, Open Graph, breadcrumb ve JSON-LD'yi buradan basar.</summary>
    public class SayfaSeo
    {
        public string Baslik { get; set; } = "";
        public string? Aciklama { get; set; }
        public string? Canonical { get; set; }          // mutlak adres
        public string? OgResim { get; set; }
        public string OgTur { get; set; } = "website";
        public bool NoIndex { get; set; }
        public string? OncekiSayfa { get; set; }
        public string? SonrakiSayfa { get; set; }
        public string AktifMenu { get; set; } = "";
        public List<(string Ad, string? Url)> Yol { get; set; } = new();   // breadcrumb (Anasayfa hariç)
        public List<object> JsonLd { get; set; } = new();
    }

    public class AnasayfaModel
    {
        public IReadOnlyList<Slider> Sliderlar { get; set; } = [];
        public IReadOnlyList<Banner> UstBannerlar { get; set; } = [];
        public IReadOnlyList<Banner> AltBannerlar { get; set; } = [];
        public IReadOnlyList<KategoriDto> Kategoriler { get; set; } = [];
        public IReadOnlyList<UrunDto> YeniUrunler { get; set; } = [];
        public IReadOnlyList<MarkaDto> Markalar { get; set; } = [];
    }

    public class UrunListeModel
    {
        public string Baslik { get; set; } = "Ürünler";
        public string? Aciklama { get; set; }           // kategori / marka metni (HTML)
        public KategoriDto? Kategori { get; set; }
        public MarkaDto? Marka { get; set; }
        public IReadOnlyList<KategoriDto> Kategoriler { get; set; } = [];
        public IReadOnlyList<MarkaDto> Markalar { get; set; } = [];
        public List<int> SeciliMarkalar { get; set; } = new();
        public string? Arama { get; set; }
        public string Sirala { get; set; } = "";
        public SayfaliSonuc<UrunDto> Sonuc { get; set; } = new();
        public string TemelAdres { get; set; } = "/urunler";   // sayfalama/filtre linkleri bu adrese eklenir

        /// <summary>Mevcut filtreleri koruyarak adres üretir (null verilen değer değişmez, "" verilen kaldırılır)</summary>
        public string Adres(int? sayfa = null, string? marka = null, string? sirala = null, int? boyut = null, string? q = null)
        {
            var p = new List<string>();
            var mk = marka ?? string.Join(",", SeciliMarkalar);
            if (!string.IsNullOrEmpty(mk)) p.Add("marka=" + mk);
            var aq = q ?? Arama;
            if (!string.IsNullOrEmpty(aq)) p.Add("q=" + Uri.EscapeDataString(aq));
            var sr = sirala ?? Sirala;
            if (!string.IsNullOrEmpty(sr)) p.Add("sirala=" + sr);
            var bt = boyut ?? Sonuc.Boyut;
            if (bt != 24) p.Add("boyut=" + bt);
            var sy = sayfa ?? Sonuc.Sayfa;
            if (sy > 1) p.Add("sayfa=" + sy);
            return TemelAdres + (p.Count > 0 ? "?" + string.Join("&", p) : "");
        }
    }

    public class UrunDetayModel
    {
        public UrunDto Urun { get; set; } = new();
        public List<KategoriDto> Kategoriler { get; set; } = new();
        public IReadOnlyList<UrunDto> Benzerler { get; set; } = [];
        public string? B2bAdres { get; set; }
    }

    public class IletisimModel
    {
        public SiteSetting Ayar { get; set; } = new();
        public ContactMessage Form { get; set; } = new();
        public UrunDto? Urun { get; set; }
        public string? Sonuc { get; set; }
        public bool Basarili { get; set; }
    }

    public class BasvuruModel
    {
        public DealerApplication Form { get; set; } = new();
        public string? Sonuc { get; set; }
        public bool Basarili { get; set; }
    }
}
