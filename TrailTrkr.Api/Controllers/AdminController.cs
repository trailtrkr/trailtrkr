using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailTrkr.Api.Services;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Api.Controllers;

/// <summary>User and role management for the admin portal. Admins only.</summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = TrailTrkrRoles.Admin)]
public sealed class AdminController(PostgresApiDatabase db) : ControllerBase
{
    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<AuthenticatedUserDto>>> GetUsers(CancellationToken ct) =>
        Ok(await db.GetUsersAsync(ct));

    /// <summary>Replaces a user's roles. Changes apply from the user's next sign-in.</summary>
    [HttpPut("users/{id:guid}/roles")]
    public async Task<ActionResult<AuthenticatedUserDto>> UpdateUserRoles(
        Guid id, [FromBody] UpdateUserRolesRequest request, CancellationToken ct)
    {
        // Match each requested name to its canonical spelling; unknown names stay null.
        var requested = (request.Roles ?? []).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var roles = requested
            .Select(name => TrailTrkrRoles.All.FirstOrDefault(role => role.Equals(name, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        if (roles.Length == 0)
            return BadRequest(new ProblemDetails { Title = "A user needs at least one role." });
        if (roles.Contains(null))
            return BadRequest(new ProblemDetails { Title = "Unknown role. Use one of: " + string.Join(", ", TrailTrkrRoles.All) });

        // Admins can't drop their own Admin role, so at least one admin always remains.
        var callerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (callerId == id.ToString("D") && !roles.Contains(TrailTrkrRoles.Admin))
            return BadRequest(new ProblemDetails { Title = "You can't remove your own Admin role." });

        if (!await db.SetUserRolesAsync(id, roles!, ct))
            return NotFound();
        return Ok(await db.GetUserByIdAsync(id, ct));
    }
}
