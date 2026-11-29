namespace B2bShop.Plugin
{
    /// <summary>Servis katmanındaki hatalar App_Data/Logs/hata-yyyyMMdd.log dosyasına yazılır.</summary>
    public static class HataKaydi
    {
        public static string Klasor { get; set; } = Path.Combine(AppContext.BaseDirectory, "App_Data", "Logs");
        private static readonly object Kilit = new();

        public static void Yaz(Exception ex, string? not = null)
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                lock (Kilit)
                    File.AppendAllText(Path.Combine(Klasor, $"hata-{DateTime.Now:yyyyMMdd}.log"),
                        $"[{DateTime.Now:HH:mm:ss}] {not} {ex}{Environment.NewLine}{Environment.NewLine}");
            }
            catch { /* kayıt hatası uygulamayı durdurmasın */ }
        }
    }
}
