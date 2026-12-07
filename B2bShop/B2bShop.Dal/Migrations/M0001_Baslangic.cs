using FluentMigrator;
using System.Reflection;
using System.Text.RegularExpressions;

namespace B2bShop.Dal.Migrations
{
    /// <summary>
    /// Başlangıç şeması: Database/ klasöründeki vitrin (dbKareShop) betiklerini sırayla çalıştırır.
    /// Bu betiklerle önceden kurulmuş veritabanında (Languages tablosu varsa) hiçbir şey yapmaz, yalnızca sürüm kaydı düşer.
    /// b2b veritabanı betikleri (02_b2b_views, 06_b2b_salt_okunur_kullanici) b2b tarafında elle çalıştırılır.
    /// Yeni şema değişiklikleri bundan sonra M0002_..., M0003_... sınıfları olarak eklenir.
    /// </summary>
    [Migration(1, "Başlangıç şeması (01-09 SQL betikleri)")]
    public class M0001_Baslangic : Migration
    {
        public override void Up()
        {
            if (Schema.Table("Languages").Exists()) return;   // mevcut kurulum
            var yeni = !Schema.Table("Banners").Exists();
            if (yeni) Betik("01_vitrin_veritabani.sql");
            if (!Schema.Table("Roles").Exists()) Betik("03_rol_kategori_marka_sosyal.sql");
            if (yeni) Betik("04_eski_site_yonlendirmeleri.sql");
            if (!Schema.Table("MailSettings").Exists()) Betik("05_mail_ayarlari.sql");
            Betik("09_dil.sql");
            Betik("08_vitrin_ingilizce_sozluk.sql");
        }

        public override void Down() => throw new NotSupportedException("Başlangıç şeması geri alınamaz.");

        /// <summary>Gömülü betiği GO'lara bölerek çalıştırır; CREATE DATABASE / USE satırları ve veritabanı adı önekleri atılır.</summary>
        private void Betik(string ad)
        {
            var asm = Assembly.GetExecutingAssembly();
            var kaynak = asm.GetManifestResourceNames().Single(x => x.EndsWith("." + ad));
            using var sr = new StreamReader(asm.GetManifestResourceStream(kaynak)!);
            var sql = sr.ReadToEnd();
            sql = Regex.Replace(sql, @"^\s*(USE\s+\w+\s*;?|IF\s+DB_ID\(.*CREATE\s+DATABASE.*)\s*$", "", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            sql = Regex.Replace(sql, @"\bdbKareShop\.dbo\.", "dbo.", RegexOptions.IgnoreCase);
            foreach (var parca in Regex.Split(sql, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(parca)) Execute.Sql(parca);
        }
    }
}
