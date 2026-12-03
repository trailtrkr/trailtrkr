
using Microsoft.AspNetCore.Identity;
using TrailTrkr.Api.Data;
using TrailTrkr.Api.Identity;

// Recognize the explicit reference data initialization option.
var seedReferenceData = args.Contains(
    "--seed-reference-data",
    StringComparer.Ordinal);

// Remove the custom option before processing standard
// ASP.NET Core configuration arguments.
var applicationArgs = args
    .Where(argument => !string.Equals(
        argument,
        "--seed-reference-data",
        StringComparison.Ordinal))
    .ToArray();

var builder = WebApplication.CreateBuilder(applicationArgs);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register the PostgreSQL/PostGIS application database context.
builder.Services.ConfigureTrailtrkrDatabase(builder.Configuration);

// Register the cookie authentication scheme backing ASP.NET Core Identity.
// SignInManager requires an authentication scheme to be present.
builder.Services.AddAuthentication(
        IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();

// Register Identity services, role support and account security policies.
builder.Services.ConfigureTrailtrkrIdentity();

// Register controlled domain reference data initialization.
builder.Services.AddScoped<ReferenceDataInitializer>();

var app = builder.Build();

// Execute reference data initialization only when explicitly
// requested. Ordinary API startup does not seed the database.
if (seedReferenceData)
{
    try
    {
        await using var scope =
            app.Services.CreateAsyncScope();

        var referenceInitializer =
            scope.ServiceProvider
                .GetRequiredService<ReferenceDataInitializer>();

        var roleInitializer =
            scope.ServiceProvider
                .GetRequiredService<RoleInitializer>();

        app.Logger.LogInformation(
            "Beginning controlled reference data initialization.");

        // Initialize the essential domain reference records.
        await referenceInitializer.InitializeAsync();

        // Initialize the standardized ASP.NET Core Identity roles.
        await roleInitializer.InitializeAsync();

        app.Logger.LogInformation(
            "Controlled reference data initialization completed.");

        Environment.ExitCode = 0;
    }
    catch (Exception exception)
    {
        app.Logger.LogError(
            exception,
            "Controlled reference data initialization failed.");

        Environment.ExitCode = 1;
    }
    finally
    {
        await app.DisposeAsync();
    }

    // Exit without starting the HTTP server.
    return;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();