using System.Text;
using Google.Cloud.Storage.V1;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TrailTrkr.Api.Data;
using TrailTrkr.Api.Identity;
using TrailTrkr.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var postgresConn = DatabaseConfiguration.GetRequiredConnectionString(builder.Configuration);

var mediaRoot = builder.Configuration["MediaStorageRoot"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "media-store");

// Register the PostgreSQL/PostGIS EF Core database context and ASP.NET Core Identity services.
builder.Services.ConfigureTrailtrkrDatabase(builder.Configuration);
builder.Services.ConfigureTrailtrkrIdentity();

var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("TrailTrkr.Api");
var dpKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(dpKeysPath))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dpKeysPath));
}

// Photos go to the Google Cloud bucket named by MediaStorage:Bucket in appsettings.json; left blank, they go to local disk.
var mediaBucket = builder.Configuration["MediaStorage:Bucket"];
builder.Services.AddSingleton<IMediaStore>(_ => string.IsNullOrWhiteSpace(mediaBucket)
    ? new LocalDiskMediaStore(mediaRoot)
    : new GcsMediaStore(StorageClient.Create(), mediaBucket));
builder.Services.AddSingleton(services => new PostgresApiDatabase(postgresConn, services.GetRequiredService<IMediaStore>()));
builder.Services.AddSingleton<JwtTokenService>();

var issuer = builder.Configuration["Jwt:Issuer"] ?? "TrailTrkr.Api";
var audience = builder.Configuration["Jwt:Audience"] ?? "TrailTrkr.Clients";
var signingKey = builder.Configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("Jwt:SigningKey is not configured.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    })
    .AddIdentityCookies();

builder.Services.AddAuthorization();

// Register controlled domain reference data initialization.
builder.Services.AddScoped<ReferenceDataInitializer>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.MigrateAsync();

    PostgresSchemaInitializer.EnsureInitialized(postgresConn, builder.Environment.ContentRootPath);

    var roleInitializer = scope.ServiceProvider.GetRequiredService<RoleInitializer>();
    await roleInitializer.InitializeAsync();
}

app.Services.GetRequiredService<PostgresApiDatabase>().EnsureAuthUsersSeeded();
app.Services.GetRequiredService<PostgresApiDatabase>().EnsureCityTrailSourceSeeded();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
await app.RunAsync();
