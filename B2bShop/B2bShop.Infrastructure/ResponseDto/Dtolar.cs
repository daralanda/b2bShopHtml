namespace B2bShop.Infrastructure.ResponseDto
{
    /// <summary>Servis dönüşü (b2b'deki ResultDto ile aynı yapı)</summary>
    public class ResultDto<T>
    {
        public bool State { get; set; }
        public string Message { get; set; } = "";
        public List<T>? List { get; set; }
        public T? Data { get; set; }
    }

    /// <summary>Kategori, marka, ürün ve içerik sayfalarının ortak SEO bilgisi</summary>
    public class SeoDto
    {
        public string Slug { get; set; } = "";
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? H1 { get; set; }
        public string? Canonical { get; set; }
        public string? OgImageUrl { get; set; }
        public bool NoIndex { get; set; }
    }

    public class KategoriDto
    {
        public int Id { get; set; }
        public int? UstId { get; set; }
        public string Ad { get; set; } = "";
        public int Seviye { get; set; }             // 1 ana, 2 alt
        public string Url { get; set; } = "";       // /kategori/ana  ya da  /kategori/ana/alt
        public string? Aciklama { get; set; }
        public string? Gorsel { get; set; }
        public int Sira { get; set; }
        public SeoDto Seo { get; set; } = new();
        public KategoriDto? Ust { get; set; }
        public List<KategoriDto> AltKategoriler { get; set; } = new();
        public int UrunSayisi { get; set; }         // alt kategorilerdekiler dahil
        public bool Gizli { get; set; }
    }

    public class MarkaDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public string? Logo { get; set; }
        public string Url { get; set; } = "";       // /marka/slug
        public string? Aciklama { get; set; }
        public int Sira { get; set; }
        public SeoDto Seo { get; set; } = new();
        public int UrunSayisi { get; set; }
        public bool Gizli { get; set; }
        public int? B2bId { get; set; }
    }

    /// <summary>Vitrin ürünü: fiyat, birim, stok, KDV, barkod YOK</summary>
    public class UrunDto
    {
        public int Id { get; set; }
        public string Kod { get; set; } = "";
        public string Ad { get; set; } = "";
        public string? Aciklama { get; set; }
        public string? KisaAciklama { get; set; }
        public int? MarkaId { get; set; }
        public MarkaDto? Marka { get; set; }
        public KategoriDto? AnaKategori { get; set; }               // breadcrumb ve canonical
        public List<int> KategoriIdler { get; set; } = new();       // çoklu kategori
        public int? B2bKategoriId { get; set; }                     // b2b'deki kategorisi (her zaman dahil)
        public List<string> Gorseller { get; set; } = new();
        public string? Gorsel => Gorseller.FirstOrDefault();
        public bool Yeni { get; set; }
        public string Url { get; set; } = "";                       // /urun/slug
        public bool Gizli { get; set; }
        public SeoDto Seo { get; set; } = new();
    }

    public class UrunFiltre
    {
        public int? KategoriId { get; set; }
        public List<int> MarkaIdler { get; set; } = new();
        public string? Arama { get; set; }
        public string Sirala { get; set; } = "";     // "", ad, ad-desc, yeni
        public int Sayfa { get; set; } = 1;
        public int Boyut { get; set; } = 24;
    }

    public class SayfaliSonuc<T>
    {
        public List<T> Liste { get; set; } = new();
        public int Toplam { get; set; }
        public int Sayfa { get; set; }
        public int Boyut { get; set; }
        public int SayfaSayisi => Boyut <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Toplam / (double)Boyut));
    }
}
