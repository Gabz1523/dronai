using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Data;

/// <summary>
/// Paleidžiant sistemą sukuria duomenų bazės lenteles pagal Db/schema.sql ir užpildo testiniais duomenimis
/// (Db/seed.sql), jei lentelių dar nėra. Su aplinkos kintamuoju DRONAI_ATKURTI=1 duomenys sukuriami iš naujo.
/// </summary>
public static class DbInit
{
    public static async Task UztikrintiAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DronaiDbContext>();
        var dir = Path.Combine(AppContext.BaseDirectory, "Db");

        var conn = db.Database.GetDbConnection();
        await conn.OpenAsync();
        try
        {
            if (Environment.GetEnvironmentVariable("DRONAI_ATKURTI") == "1")
            {
                logger.LogWarning("DRONAI_ATKURTI=1: duomenų bazės schema kuriama iš naujo");
                await Vykdyti(conn, "DROP SCHEMA public CASCADE; CREATE SCHEMA public;");
            }

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT to_regclass('public.trasa') IS NOT NULL";
                if (await cmd.ExecuteScalarAsync() is true) return;
            }

            logger.LogInformation("Kuriamos lentelės pagal schema.sql ir įkeliami testiniai duomenys");
            await Vykdyti(conn, await File.ReadAllTextAsync(Path.Combine(dir, "schema.sql")));
            await Vykdyti(conn, await File.ReadAllTextAsync(Path.Combine(dir, "seed.sql")));
        }
        finally
        {
            await conn.CloseAsync();
        }
    }

    private static async Task Vykdyti(DbConnection conn, string sql)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }
}
