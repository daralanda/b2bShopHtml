using B2bShop.Plugin;
using System.Collections.Concurrent;
using System.Text.Json;

namespace B2bShop.Infrastructure.Service.ResimKontrolService
{
    public interface IResimKontrolService
    {
        /// <summary>Resim sunucuda var mı? Henüz kontrol edilmediyse true (gösterilir).</summary>
        bool Var(string? url);
        /// <summary>Bilinmeyen adresleri arka planda kontrol eder; yeni eksik bulunursa Degisti tetiklenir.</summary>
        void Kontrol(IEnumerable<string> urller);
        event Action? Degisti;
    }

    /// <summary>
    /// b2b'deki görsel kayıtlarının bir kısmının dosyası sunucuda yok; tarayıcıda 404 hatası ve kırık görsel olmasın diye
    /// adresler arka planda HEAD isteğiyle bir kez kontrol edilir. Sonuç App_Data/resim-durum.json'da saklanır,
    /// eksik olanlar 24 saatte bir yeniden denenir. Eksik görsel vitrine hiç gönderilmez.
    /// </summary>
    public class ResimKontrolService : IResimKontrolService
    {
        private sealed record Durum(bool Var, DateTime Tarih);
        private readonly ConcurrentDictionary<string, Durum> _durum = new();
        private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };
        private readonly string _dosya;
        private int _calisiyor;
        public event Action? Degisti;

        public ResimKontrolService(string dosya)
        {
            _dosya = dosya;
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("KareVitrin-ResimKontrol/1.0");
            try
            {
                if (File.Exists(_dosya))
                    foreach (var (k, v) in JsonSerializer.Deserialize<Dictionary<string, Durum>>(File.ReadAllText(_dosya)) ?? new())
                        _durum[k] = v;
            }
            catch (Exception ex) { HataKaydi.Yaz(ex, "Resim durum dosyası okunamadı"); }
        }

        public bool Var(string? url) => string.IsNullOrEmpty(url) || !_durum.TryGetValue(url, out var d) || d.Var;

        private bool Gerekli(string url) => !_durum.TryGetValue(url, out var d) || (!d.Var && d.Tarih < DateTime.Now.AddHours(-24));

        public void Kontrol(IEnumerable<string> urller)
        {
            var liste = urller.Where(u => u.StartsWith("http", StringComparison.OrdinalIgnoreCase)).Distinct().Where(Gerekli).ToList();
            if (liste.Count == 0 || Interlocked.Exchange(ref _calisiyor, 1) == 1) return;
            _ = Task.Run(async () =>
            {
                var yeniEksik = false;
                try
                {
                    await Parallel.ForEachAsync(liste, new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (url, ct) =>
                    {
                        bool? var = null;
                        try
                        {
                            using var r = await _http.SendAsync(new HttpRequestMessage(HttpMethod.Head, url), ct);
                            if (r.IsSuccessStatusCode) var = true;
                            else if ((int)r.StatusCode is 404 or 410) var = false;
                        }
                        catch { /* ağ hatası: bilinmiyor say, sonra yeniden denenir */ }
                        if (var == null) return;
                        _durum[url] = new Durum(var.Value, DateTime.Now);
                        if (var == false) yeniEksik = true;
                    });
                    Directory.CreateDirectory(Path.GetDirectoryName(_dosya)!);
                    File.WriteAllText(_dosya, JsonSerializer.Serialize(_durum.ToDictionary(x => x.Key, x => x.Value)));
                }
                catch (Exception ex) { HataKaydi.Yaz(ex, "Resim kontrolü"); }
                finally { Interlocked.Exchange(ref _calisiyor, 0); }
                if (yeniEksik) Degisti?.Invoke();
            });
        }
    }
}
