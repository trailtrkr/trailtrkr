using Npgsql;

namespace TrailTrkr.Api.Services;

/// <summary>
/// Initializes the local PostgreSQL + PostGIS database using TrailTrkr_InitialSchema.sql
/// and applies idempotent reference &amp; starter domain seed data.
/// </summary>
public static class PostgresSchemaInitializer
{
    public static void EnsureInitialized(string connectionString, string contentRootPath)
    {
        using var conn = new NpgsqlConnection(connectionString);
        conn.Open();

        bool schemaExists;
        using (var checkCmd = new NpgsqlCommand("SELECT to_regclass('public.trails') IS NOT NULL;", conn))
        {
            schemaExists = checkCmd.ExecuteScalar() is true;
        }

        if (!schemaExists)
        {
            var schemaPath = ResolveSqlPath(contentRootPath, "TrailTrkr_InitialSchema.sql");
            var schemaSql = File.ReadAllText(schemaPath).TrimStart('\uFEFF');
            using var schemaCmd = new NpgsqlCommand(schemaSql, conn);
            schemaCmd.CommandTimeout = 120;
            schemaCmd.ExecuteNonQuery();
        }

        // var seedPath = ResolveSqlPath(contentRootPath, "TrailTrkr_SeedData.sql");
        // if (File.Exists(seedPath))
        // {
        //     var seedSql = File.ReadAllText(seedPath).TrimStart('\uFEFF');
        //     using var seedCmd = new NpgsqlCommand(seedSql, conn);
        //     seedCmd.CommandTimeout = 60;
        //     seedCmd.ExecuteNonQuery();
        // }
    }

    private static string ResolveSqlPath(string contentRootPath, string fileName)
    {
        var candidate = Path.Combine(contentRootPath, "Database", fileName);
        if (File.Exists(candidate))
            return candidate;

        var baseCandidate = Path.Combine(AppContext.BaseDirectory, "Database", fileName);
        if (File.Exists(baseCandidate))
            return baseCandidate;

        throw new FileNotFoundException($"Required SQL script '{fileName}' was not found under Database/.");
    }
}
