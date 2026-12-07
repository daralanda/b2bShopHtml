using FluentMigrator.Runner;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace B2bShop.Dal.Migrations
{
    /// <summary>Vitrin veritabanını (yoksa) oluşturur ve bekleyen FluentMigrator migration'larını uygular.</summary>
    public static class VeritabaniKurulum
    {
        public static IServiceCollection AddShopMigration(this IServiceCollection services, string baglanti) =>
            services.AddFluentMigratorCore()
                .ConfigureRunner(rb => rb.AddSqlServer().WithGlobalConnectionString(baglanti).ScanIn(typeof(M0001_Baslangic).Assembly).For.Migrations())
                .AddLogging(l => l.AddFluentMigratorConsole());

        public static void Uygula(IServiceProvider sp, string baglanti)
        {
            var csb = new SqlConnectionStringBuilder(baglanti);
            var db = csb.InitialCatalog;
            csb.InitialCatalog = "master";
            using (var c = new SqlConnection(csb.ConnectionString))
            {
                c.Open();
                using var cmd = c.CreateCommand();
                cmd.CommandText = "IF DB_ID(@n) IS NULL EXEC('CREATE DATABASE [' + @n + ']')";
                cmd.Parameters.AddWithValue("@n", db.Replace("]", "]]"));
                cmd.ExecuteNonQuery();
            }
            using var kapsam = sp.CreateScope();
            kapsam.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
        }
    }
}
