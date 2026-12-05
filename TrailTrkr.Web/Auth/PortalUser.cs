using System.Security.Claims;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Web.Auth;

/// <summary>Role checks for the signed-in portal user.</summary>
public static class PortalUser
{
    /// <summary>Whether the user holds a staff role that may use the portal.</summary>
    public static bool IsStaff(this ClaimsPrincipal user) =>
        user.IsInRole(TrailTrkrRoles.Admin)
        || user.IsInRole(TrailTrkrRoles.Reviewer)
        || user.IsInRole(TrailTrkrRoles.Scientist)
        || user.IsInRole(TrailTrkrRoles.City);

    /// <summary>Landing page for the user's role, or sign-in when they have none.</summary>
    public static string HomePath(this ClaimsPrincipal user) =>
        user.IsInRole(TrailTrkrRoles.Admin) ? "/admin/users"
        : user.IsInRole(TrailTrkrRoles.Reviewer) ? "/review"
        : user.IsInRole(TrailTrkrRoles.Scientist) ? "/analysis"
        : user.IsInRole(TrailTrkrRoles.City) ? "/city/trails"
        : "/login";

    /// <summary>How a role is shown in the portal; the SDS calls Scientists "Researchers".</summary>
    public static string RoleLabel(string role) => role switch
    {
        TrailTrkrRoles.Scientist => "Researcher",
        TrailTrkrRoles.TrailUser => "Trail user",
        _ => role,
    };
}
