using Microsoft.AspNetCore.Authentication.Cookies;
using Radzen;
using TrailTrkr.Shared.Api;
using TrailTrkr.Web.Auth;
using TrailTrkr.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Serve Radzen's and Blazor's files outside Development too, for the "prod api" launch profile.
// Published builds have these files in wwwroot already, so this changes nothing there.
builder.WebHost.UseStaticWebAssets();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Radzen UI components (data grids, charts, dialogs, notifications).
builder.Services.AddRadzenComponents();

// Cookie authentication for the portal. Sign-in checks credentials with
// TrailTrkr.Api and keeps its access token in the cookie.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/access-denied";
        // Sliding renewal would outlive the API token, so expire with it instead.
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5024/";
builder.Services.AddHttpClient<TrailApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl.EndsWith('/') ? apiBaseUrl : apiBaseUrl + "/");
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();

// Sign-in/sign-out form handlers, backed by TrailTrkr.Api.
app.MapPortalAuthEndpoints();

app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode();

app.Run();
