using Microsoft.AspNetCore.Identity;
using TrailTrkr.Api.Data;
using TrailTrkr.Api.Identity;

var builder = WebApplication.CreateBuilder(args);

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

var app = builder.Build();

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
