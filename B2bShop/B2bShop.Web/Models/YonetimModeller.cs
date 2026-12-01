namespace B2bShop.Web.Models
{
    /// <summary>Genel form/liste ekranlarında bir alanın tanımı</summary>
    public record Alan(string Ad, string Etiket, string Tur = "metin", bool Zorunlu = false, string? Ipucu = null,
                       (string Deger, string Metin)[]? Secenekler = null, bool SadeceOku = false, int Genislik = 6)
    {
        // Tur: metin, uzun, html, sayi, ondalik, bool, resim, secim, tarih, eposta
        public static Alan[] SeoAlanlari() =>
        [
            new("Slug", "Adres (slug)", Ipucu: "Boş bırakılırsa addan üretilir. Küçük harf, Türkçe karaktersiz; boşluklar - olur. Değişirse eski adres 301 ile yönlendirilir."),
            new("H1", "Sayfa başlığı (H1)", Ipucu: "Boşsa ad kullanılır."),
            new("MetaTitle", "Meta başlık (title)", Ipucu: "En fazla 70 karakter. Boşsa otomatik."),
            new("MetaDescription", "Meta açıklama", "uzun", Ipucu: "En fazla 160 karakter. Arama sonucunda görünen metin.", Genislik: 12),
            new("Canonical", "Canonical adres", Ipucu: "Genelde boş bırakın."),
            new("OgImageUrl", "Paylaşım görseli", "resim"),
            new("NoIndex", "Arama motorunda gösterme (noindex)", "bool"),
        ];
    }

    /// <summary>Genel liste/form ekranı modeli</summary>
    public class CrudModel
    {
        public string Baslik { get; set; } = "";
        public string Rota { get; set; } = "";          // /yonetim/slider
        public Alan[] Alanlar { get; set; } = [];
        public string[] ListeKolonlari { get; set; } = [];
        public bool Ekle { get; set; } = true;
        public bool SilVar { get; set; } = true;
        public bool Kaydet { get; set; } = true;                // düzenleme/ekleme yetkisi
        public (string Metin, string Url, string Ikon)[] EkIslemler { get; set; } = [];
        public IEnumerable<object> Kayitlar { get; set; } = [];
        public object? Kayit { get; set; }
        public int Id { get; set; }
        public string? Mesaj { get; set; }
        public bool Basarili { get; set; }
        public string? OnizleUrl { get; set; }           // vitrinde görüntüle

        public static object? Deger(object? o, string ad) => o?.GetType().GetProperty(ad)?.GetValue(o);
    }

    public class GirisModel
    {
        public string Eposta { get; set; } = "";
        public string Parola { get; set; } = "";
        public string? Donus { get; set; }
        public string? Hata { get; set; }
        public bool Kurulum { get; set; }
        public string AdSoyad { get; set; } = "";
        public string? Anahtar { get; set; }
        public bool AnahtarGerekli { get; set; }
    }
}
