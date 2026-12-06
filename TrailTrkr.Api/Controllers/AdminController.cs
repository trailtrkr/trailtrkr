using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using TrailTrkr.Api.Services;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Api.Controllers;

/// <summary>User, role, and mobile report preset management for the admin portal. Admins only.</summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = TrailTrkrRoles.Admin)]
public sealed partial class AdminController(PostgresApiDatabase db) : ControllerBase
{
    [GeneratedRegex("^[A-Z][A-Z0-9_]*$")]
    private static partial Regex ConditionCodeRegex();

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

    [HttpPost("condition-types")]
    public async Task<ActionResult<ConditionTypeDto>> CreateConditionType(
        [FromBody] ConditionTypeRequest request, CancellationToken ct)
    {
        if (ValidateConditionType(request) is { } problem)
            return BadRequest(new ProblemDetails { Title = problem });

        try
        {
            var created = await db.CreateConditionTypeAsync(request, ct);
            return Created($"api/v1/condition-types/{created.Id}", created);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new ProblemDetails { Title = "A condition / phenomenon type with that code already exists." });
        }
    }

    [HttpPut("condition-types/{id:guid}")]
    public async Task<ActionResult<ConditionTypeDto>> UpdateConditionType(
        Guid id, [FromBody] ConditionTypeRequest request, CancellationToken ct)
    {
        if (ValidateConditionType(request) is { } problem)
            return BadRequest(new ProblemDetails { Title = problem });

        try
        {
            var updated = await db.UpdateConditionTypeAsync(id, request, ct);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new ProblemDetails { Title = "A condition / phenomenon type with that code already exists." });
        }
    }

    [HttpDelete("condition-types/{id:guid}")]
    public async Task<IActionResult> DeleteConditionType(Guid id, CancellationToken ct)
    {
        var (found, inUse) = await db.DeleteConditionTypeAsync(id, ct);
        if (!found) return NotFound();
        if (inUse)
            return Conflict(new ProblemDetails { Title = "This condition type is used by existing reports and cannot be deleted." });
        return NoContent();
    }

    [HttpGet("species")]
    public async Task<ActionResult<IReadOnlyList<SpeciesDto>>> GetAllSpecies(CancellationToken ct) =>
        Ok(await db.GetAllSpeciesAsync(ct));

    [HttpPost("species")]
    public async Task<ActionResult<SpeciesDto>> CreateSpecies(
        [FromBody] SpeciesRequest request, CancellationToken ct)
    {
        if (ValidateSpecies(request) is { } problem)
            return BadRequest(new ProblemDetails { Title = problem });

        try
        {
            var created = await db.CreateSpeciesAsync(request, ct);
            return Created($"api/v1/species/{created.Id}", created);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new ProblemDetails { Title = "A species with that scientific name already exists." });
        }
    }

    [HttpPut("species/{id:guid}")]
    public async Task<ActionResult<SpeciesDto>> UpdateSpecies(
        Guid id, [FromBody] SpeciesRequest request, CancellationToken ct)
    {
        if (ValidateSpecies(request) is { } problem)
            return BadRequest(new ProblemDetails { Title = problem });

        try
        {
            var updated = await db.UpdateSpeciesAsync(id, request, ct);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new ProblemDetails { Title = "A species with that scientific name already exists." });
        }
    }

    [HttpDelete("species/{id:guid}")]
    public async Task<IActionResult> DeleteSpecies(Guid id, CancellationToken ct)
    {
        var (found, inUse) = await db.DeleteSpeciesAsync(id, ct);
        if (!found) return NotFound();
        if (inUse)
            return Conflict(new ProblemDetails { Title = "This species tag is used by existing wildlife observations and cannot be deleted." });
        return NoContent();
    }

    private static string? ValidateConditionType(ConditionTypeRequest request)
    {
        var code = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        var name = request.Name?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return "Enter a display name of 1 to 100 characters.";
        if (string.IsNullOrWhiteSpace(code) || code.Length > 50 || !ConditionCodeRegex().IsMatch(code))
            return "Code must start with A-Z and contain only A-Z, 0-9, or underscores (max 50 characters).";
        return null;
    }

    private static string? ValidateSpecies(SpeciesRequest request)
    {
        var sci = request.ScientificName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(sci) || sci.Length > 255)
            return "Enter a scientific name of 1 to 255 characters.";
        if (request.CommonName?.Trim().Length > 255)
            return "Common name can be at most 255 characters.";
        if (request.TaxonomicGroup?.Trim().Length > 100)
            return "Category / taxonomic group can be at most 100 characters.";
        return null;
    }
}
