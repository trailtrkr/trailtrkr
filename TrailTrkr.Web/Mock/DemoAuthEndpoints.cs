using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace TrailTrkr.Web.Mock;

/// <summary>Form-post sign-in and sign-out handlers for the portal mockup.</summary>
public static class DemoAuthEndpoints
{
    public static IEndpointRouteBuilder MapDemoAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/login", async (HttpContext http, [FromForm] string? email,
            [FromForm] string? password, [FromForm] string? returnUrl) =>
        {
            var account = DemoAccount.Find(email);
            if (account is null || string.IsNullOrWhiteSpace(password))
            {
                return Results.LocalRedirect("/login?error=invalid");
            }
            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, account.DisplayName),
                new Claim(ClaimTypes.Email, account.Email),
                new Claim(ClaimTypes.Role, account.Role),
            ], CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(new ClaimsPrincipal(identity));

            // Follow only local return URLs, to prevent open redirects.
            return Results.LocalRedirect(IsLocal(returnUrl) ? returnUrl! : account.HomePath);
        });

        app.MapPost("/auth/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync();
            return Results.LocalRedirect("/login");
        });

        return app;
    }

    private static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url) && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
}
