using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailTrkr.Api.Services;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Api.Controllers;

/// <summary>
/// Official trails that City accounts publish under the city trail source. Admins may too.
/// The public catalog (GET api/v1/trails) lists them alongside the other sources.
/// </summary>
[ApiController]
[Route("api/v1/city")]
[Authorize(Roles = TrailTrkrRoles.CityAccess)]
public sealed class CityController(PostgresApiDatabase db) : ControllerBase
{
    private Guid CallerId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("trails")]
    public async Task<ActionResult<TrailContractDto>> CreateTrail([FromBody] CityTrailRequest request, CancellationToken ct)
    {
        if (Validate(request) is { } problem)
            return BadRequest(new ProblemDetails { Title = problem });

        var id = await db.CreateCityTrailAsync(CallerId, request, ct);
        return Created($"api/v1/trails/{id}", await db.GetTrailAsync(id, ct));
    }

    [HttpPut("trails/{id:guid}")]
    public async Task<ActionResult<TrailContractDto>> UpdateTrail(
        Guid id, [FromBody] CityTrailRequest request, CancellationToken ct)
    {
        if (Validate(request) is { } problem)
            return BadRequest(new ProblemDetails { Title = problem });

        // Only city trails can be edited here; other sources' trails are a 404.
        if (!await db.UpdateCityTrailAsync(id, request, ct))
            return NotFound();
        return Ok(await db.GetTrailAsync(id, ct));
    }

    /// <summary>Copies a shared community trail into the catalog. Each one can be promoted once.</summary>
    [HttpPost("community-trails/{id:guid}/promote")]
    public async Task<ActionResult<TrailContractDto>> PromoteCommunityTrail(Guid id, CancellationToken ct)
    {
        var (trailId, alreadyInCatalog) = await db.PromoteCommunityTrailAsync(id, CallerId, ct);
        if (alreadyInCatalog)
            return Conflict(new ProblemDetails { Title = "This community trail is already in the catalog." });
        if (trailId is not Guid newId)
            return NotFound();
        return Created($"api/v1/trails/{newId}", await db.GetTrailAsync(newId, ct));
    }

    // Mirrors the trails table's limits, so bad input is a 400 rather than a database error.
    private static string? Validate(CityTrailRequest request) =>
        string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200 ? "Enter a trail name of up to 200 characters."
        : request.ParkOrRegion?.Trim().Length > 200 ? "Park or region can be at most 200 characters."
        : !Enum.IsDefined(request.Difficulty) ? "Unknown difficulty."
        : request.LengthMiles is <= 0 or >= 1_000_000 ? "Length must be a positive number of miles."
        : request.ElevationGainFeet < 0 || request.EstimatedDurationMinutes <= 0 ? "Elevation gain and duration can't be negative."
        : request.Trailhead?.IsValid() != true ? "Enter the trailhead's latitude and longitude."
        : ValidatePath(request.Path);

    private static string? ValidatePath(GeoLineStringDto? path)
    {
        if (path?.Coordinates is not { Length: > 0 } raw)
            return null;

        if (raw.Any(p => p is not { Length: >= 2 }
                         || !double.IsFinite(p[0]) || !double.IsFinite(p[1])
                         || p[0] is < -180 or > 180
                         || p[1] is < -90 or > 90))
        {
            return "Trail route coordinates must be valid WGS84 [longitude, latitude] pairs.";
        }

        return PostgresApiDatabase.NormalizeLineCoordinates(raw).Length < 2
            ? "A trail route needs at least two distinct GPS points."
            : null;
    }
}
