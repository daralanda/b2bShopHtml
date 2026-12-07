using FluentMigrator;

namespace B2bShop.Dal.Migrations
{
    /// <summary>Site Ayarları'na vitrin önbellek süresi (dakika) alanı</summary>
    [Migration(2, "SiteSettings.CacheMinutes")]
    public class M0002_OnbellekSuresi : Migration
    {
        public override void Up()
        {
            if (!Schema.Table("SiteSettings").Column("CacheMinutes").Exists())
                Alter.Table("SiteSettings").AddColumn("CacheMinutes").AsInt32().NotNullable().WithDefaultValue(10);
        }

        public override void Down() => Delete.Column("CacheMinutes").FromTable("SiteSettings");
    }
}
