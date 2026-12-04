using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TrailTrkr.Api.Data;

/// <summary>
/// Supplies an ApplicationDbContext to the Entity Framework Core
/// command-line tooling, which must build the model without the
/// application's runtime configuration.
///
/// Model-only commands such as "migrations add" never open a
/// connection. Commands that reach the database, such as
/// "database update", require a real connection string in the
/// TRAILTRKR_DESIGNTIME_CONNECTION environment variable.
/// </summary>
public class DesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    // Deliberately not a usable set of credentials.
    private const string PlaceholderConnectionString =
        "Host=localhost;Database=trailtrkr_designtime;Username=postgres";

    private const string ConnectionEnvironmentVariable =
        "TRAILTRKR_DESIGNTIME_CONNECTION";

    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(
            ConnectionEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = PlaceholderConnectionString;
        }

        var optionsBuilder =
            new DbContextOptionsBuilder<ApplicationDbContext>();

        // Match the runtime spatial type configuration.
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsqlOptions => npgsqlOptions.UseNetTopologySuite());

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
