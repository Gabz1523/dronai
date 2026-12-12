using Npgsql;

namespace Dronai.Api.Data;

/// <summary>
/// Prisijungimo prie PostgreSQL eilutė. Kūrimo aplinkoje imama iš appsettings.json (vietinė duomenų bazė), o debesyje –
/// iš aplinkos kintamojo, kurį nustato Neon integracija (postgresql://naudotojas:slaptazodis@serveris/baze).
/// </summary>
public static class DbPrisijungimas
{
    private static readonly string[] Kintamieji = ["DATABASE_URL_UNPOOLED", "DATABASE_URL", "POSTGRES_URL"];

    public static string Eilute(IConfiguration config, IHostEnvironment env)
    {
        if (!env.IsDevelopment())
        {
            var url = Kintamieji.Select(k => config[k]).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
            if (url is not null) return IsUrl(url);
        }
        return config.GetConnectionString("Dronai")
               ?? throw new InvalidOperationException("Nenurodytas prisijungimas prie duomenų bazės (ConnectionStrings:Dronai)");
    }

    /// <summary>Npgsql nepriima postgresql:// adreso, todėl jis išskaidomas į atskirus parametrus.</summary>
    private static string IsUrl(string url)
    {
        var uri = new Uri(url);
        var prisijungimas = uri.UserInfo.Split(':', 2);
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(prisijungimas[0]),
            Password = prisijungimas.Length > 1 ? Uri.UnescapeDataString(prisijungimas[1]) : null,
            SslMode = uri.Query.Contains("sslmode=disable") ? SslMode.Disable : SslMode.VerifyFull,
            MaxPoolSize = 10,
            Timeout = 30,
        }.ConnectionString;
    }
}
