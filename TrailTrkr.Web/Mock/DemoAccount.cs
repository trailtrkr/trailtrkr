namespace TrailTrkr.Web.Mock;

/// <summary>
/// Portal role names. These match ApplicationRoles in TrailTrkr.Api.
/// </summary>
public static class PortalRoles
{
    public const string Reviewer = "Reviewer";
    public const string Scientist = "Scientist";
    public const string Admin = "Admin";

    // Comma-separated role lists for [Authorize] and AuthorizeView.
    public const string ReviewAccess = Reviewer + "," + Admin;
    public const string AnalysisAccess = Scientist + "," + Admin;
}

/// <summary>
/// Hardcoded demo accounts for the portal mockup. No passwords are
/// stored and any non-empty password is accepted. Replace with a call
/// to POST /api/v1/auth/login once the API is available.
/// </summary>
public sealed record DemoAccount(string Email, string DisplayName, string Role)
{
    public static IReadOnlyList<DemoAccount> All { get; } =
    [
        new("reviewer@trailtrkr.test", "Demo Reviewer", PortalRoles.Reviewer),
        new("researcher@trailtrkr.test", "Demo Researcher", PortalRoles.Scientist),
        new("admin@trailtrkr.test", "Demo Admin", PortalRoles.Admin),
    ];

    public static DemoAccount? Find(string? email) =>
        All.FirstOrDefault(account => string.Equals(
            account.Email, email?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Landing page for this account's role.</summary>
    public string HomePath =>
        Role == PortalRoles.Scientist ? "/analysis" : "/review";
}
