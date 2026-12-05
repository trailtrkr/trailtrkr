using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Web.Mock;

/// <summary>
/// Hardcoded demo accounts for the portal mockup. No passwords are
/// stored and any non-empty password is accepted. Replace with a call
/// to POST /api/v1/auth/login once the API is available.
/// </summary>
public sealed record DemoAccount(string Email, string DisplayName, string Role)
{
    public static IReadOnlyList<DemoAccount> All { get; } =
    [
        new("reviewer@trailtrkr.test", "Demo Reviewer", TrailTrkrRoles.Reviewer),
        new("researcher@trailtrkr.test", "Demo Researcher", TrailTrkrRoles.Scientist),
        new("admin@trailtrkr.test", "Demo Admin", TrailTrkrRoles.Admin),
    ];

    public static DemoAccount? Find(string? email) =>
        All.FirstOrDefault(account => string.Equals(
            account.Email, email?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Landing page for this account's role.</summary>
    public string HomePath =>
        Role == TrailTrkrRoles.Scientist ? "/analysis" : "/review";
}
