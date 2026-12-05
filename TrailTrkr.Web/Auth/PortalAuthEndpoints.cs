using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Web.Auth;

/// <summary>Form-post sign-in and sign-out handlers that authenticate against TrailTrkr.Api.</summary>
public static class PortalAuthEndpoints
{
    /// <summary>Claim holding the user's TrailTrkr.Api access token.</summary>
    public const string AccessTokenClaim = "trailtrkr:access_token";

    public static IEndpointRouteBuilder MapPortalAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/login", async (HttpContext http, TrailApiClient api, [FromForm] string? email,
            [FromForm] string? password, [FromForm] string? returnUrl) =>
        {
            AuthTokenResponse token;
            try
            {
                token = await api.LoginAsync(
                    new LoginRequest(email?.Trim() ?? "", password ?? ""), http.RequestAborted);
            }
            catch (TrailApiException ex) when (ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            {
                return Results.LocalRedirect(LoginUrl("invalid", returnUrl));
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return Results.LocalRedirect(LoginUrl("unavailable", returnUrl));
            }

            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, token.User.Id.ToString()),
                new Claim(ClaimTypes.Name, token.User.DisplayName),
                new Claim(ClaimTypes.Email, token.User.Email),
                new Claim(AccessTokenClaim, token.AccessToken),
                .. token.User.Roles.Select(role => new Claim(ClaimTypes.Role, role)),
            ], CookieAuthenticationDefaults.AuthenticationScheme);
            var user = new ClaimsPrincipal(identity);

            // Trail users without a staff role can't use the portal.
            if (!user.IsStaff())
            {
                return Results.LocalRedirect(LoginUrl("no-access", returnUrl));
            }

            // The portal session ends when the API token does.
            await http.SignInAsync(user, new AuthenticationProperties { ExpiresUtc = token.ExpiresAtUtc });

            // Follow only local return URLs, to prevent open redirects.
            return Results.LocalRedirect(IsLocal(returnUrl) ? returnUrl! : user.HomePath());
        });

        app.MapPost("/auth/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync();
            return Results.LocalRedirect("/login");
        });

        return app;
    }

    // Keep the return URL so a retry still lands on the page the user asked for.
    private static string LoginUrl(string error, string? returnUrl) =>
        IsLocal(returnUrl)
            ? $"/login?error={error}&ReturnUrl={Uri.EscapeDataString(returnUrl!)}"
            : $"/login?error={error}";

    private static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url) && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
}
