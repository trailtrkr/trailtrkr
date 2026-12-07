using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailTrkr.Api.Services;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class TrailsV1Controller(PostgresApiDatabase db) : ControllerBase
{
    private const string EndUserAndStaffRoles = "TrailUser,Reviewer,Scientist,Admin";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private Guid? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    // Admins see every report, including other users' private ones.
    private bool IsAdmin => User.IsInRole(TrailTrkrRoles.Admin);

    // Reviewers need private reports too, so the review queue holds every report awaiting review.
    private bool SeesPrivateReports => IsAdmin || User.IsInRole(TrailTrkrRoles.Reviewer);

    [HttpGet("trails")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<TrailContractDto>>> GetTrails([FromQuery] string? q, CancellationToken ct) =>
        Ok(await db.GetTrailsAsync(q, ct));

    [HttpGet("trails/{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<TrailContractDto>> GetTrail(Guid id, CancellationToken ct)
    {
        var trail = await db.GetTrailAsync(id, ct);
        return trail is null ? NotFound() : Ok(trail);
    }

    [HttpGet("trails/{id:guid}/reports")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ReportDto>>> GetTrailReports(Guid id, CancellationToken ct) =>
        Ok(await db.GetReportsAsync(id, TryGetUserId(), IsAdmin, ct));

    [HttpGet("reports")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    public async Task<ActionResult<IReadOnlyList<ReportDto>>> GetAllReports(CancellationToken ct) =>
        Ok(await db.GetReportsAsync(null, TryGetUserId(), SeesPrivateReports, ct));

    [HttpGet("trails/{id:guid}/notices")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<OfficialTrailNoticeDto>>> GetTrailNotices(Guid id, CancellationToken ct) =>
        Ok(await db.GetNoticesAsync(id, ct));

    [HttpGet("trails/{id:guid}/safety")]
    [AllowAnonymous]
    public async Task<ActionResult<TrailSafetyAssessmentDto>> GetTrailSafety(Guid id, CancellationToken ct)
    {
        var safety = await db.GetLatestSafetyAsync(id, ct);
        return safety is null ? NotFound() : Ok(safety);
    }

    [HttpGet("report-types")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ReportTypeDto>>> GetReportTypes(CancellationToken ct) =>
        Ok(await db.GetReportTypesAsync(ct));

    [HttpGet("report-statuses")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ReportStatusDto>>> GetReportStatuses(CancellationToken ct) =>
        Ok(await db.GetReportStatusesAsync(ct));

    [HttpGet("condition-types")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ConditionTypeDto>>> GetConditionTypes(CancellationToken ct) =>
        Ok(await db.GetConditionTypesAsync(ct));

    [HttpGet("species")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<SpeciesDto>>> GetSpecies([FromQuery] string? q, CancellationToken ct) =>
        Ok(await db.SearchSpeciesAsync(q, ct));

    [HttpGet("safety-factors")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<SafetyFactorDto>>> GetSafetyFactors(CancellationToken ct) =>
        Ok(await db.GetSafetyFactorsAsync(ct));

    [HttpPost("observations")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    [Consumes("application/json")]
    public async Task<ActionResult<ReportSubmissionResult>> PostObservationJson(
        [FromBody] CreateWildlifeObservationRequest request, CancellationToken ct)
    {
        if (TryGetUserId() is not Guid userId) return Unauthorized();
        if (!request.Location.IsValid())
            return BadRequest(new ProblemDetails { Title = "Invalid WGS84 coordinates." });

        var result = await db.CreateWildlifeAsync(userId, request, null, ct);
        return Created($"api/v1/observations/{result.ReportId}", result);
    }

    [HttpPost("observations")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ReportSubmissionResult>> PostObservationMultipart(
        [FromForm] string metadata, [FromForm] List<IFormFile> media, CancellationToken ct)
    {
        if (TryGetUserId() is not Guid userId) return Unauthorized();
        var request = JsonSerializer.Deserialize<CreateWildlifeObservationRequest>(metadata, JsonOptions);
        if (request is null || !request.Location.IsValid())
            return BadRequest(new ProblemDetails { Title = "Invalid observation metadata or location." });

        var photos = await ReadUploadsAsync(media, ct);
        var result = await db.CreateWildlifeAsync(userId, request, photos, ct);
        return Created($"api/v1/observations/{result.ReportId}", result);
    }

    [HttpPost("conditions")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    [Consumes("application/json")]
    public async Task<ActionResult<ReportSubmissionResult>> PostConditionJson(
        [FromBody] CreateTrailConditionRequest request, CancellationToken ct)
    {
        if (TryGetUserId() is not Guid userId) return Unauthorized();
        if (request.TrailId == Guid.Empty || string.IsNullOrWhiteSpace(request.Description) || !request.Location.IsValid())
            return BadRequest(new ProblemDetails { Title = "TrailId, description, and valid WGS84 location are required." });

        var result = await db.CreateConditionAsync(userId, request, ct);
        return Created($"api/v1/conditions/{result.ReportId}", result);
    }

    [HttpPost("conditions")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ReportSubmissionResult>> PostConditionMultipart(
        [FromForm] string metadata, [FromForm] List<IFormFile> media, CancellationToken ct)
    {
        if (TryGetUserId() is not Guid userId) return Unauthorized();
        if (media.Any(f => f.Length > 0))
            return BadRequest(new ProblemDetails { Title = "Photo attachments are only supported on wildlife observations." });

        var request = JsonSerializer.Deserialize<CreateTrailConditionRequest>(metadata, JsonOptions);
        if (request is null || request.TrailId == Guid.Empty || string.IsNullOrWhiteSpace(request.Description) || !request.Location.IsValid())
            return BadRequest(new ProblemDetails { Title = "Invalid condition metadata." });

        var result = await db.CreateConditionAsync(userId, request, ct);
        return Created($"api/v1/conditions/{result.ReportId}", result);
    }

    [HttpGet("reports/{id:guid}/reviews")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ReportReviewDto>>> GetReportReviews(Guid id, CancellationToken ct) =>
        Ok(await db.GetReportReviewsAsync(id, ct));

    [HttpPost("reviews/{observationId:guid}/decisions")]
    [Authorize(Roles = TrailTrkrRoles.ReviewAccess)]
    public async Task<ActionResult<IReadOnlyList<ReportReviewDto>>> PostReviewDecision(
        Guid observationId, [FromBody] SubmitReviewDecisionRequest decision, CancellationToken ct)
    {
        if (TryGetUserId() is not Guid reviewerId) return Unauthorized();
        try
        {
            var (found, conflict, reviews) = await db.SubmitReviewDecisionAsync(reviewerId, observationId, decision, ct);
            if (!found) return NotFound();
            if (conflict) return Conflict(new ProblemDetails { Title = "Version conflict. Reload the report before reviewing." });
            return Ok(reviews);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = ex.Message });
        }
    }

    [HttpGet("exports/observations")]
    [Authorize(Roles = TrailTrkrRoles.AnalysisAccess)]
    public async Task<ActionResult<IReadOnlyList<ReportDto>>> ExportObservations(CancellationToken ct) =>
        Ok(await db.GetReportsAsync(null, TryGetUserId(), IsAdmin, ct));

    [HttpGet("media/{mediaId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetMediaBlob(Guid mediaId, CancellationToken ct)
    {
        var blob = await db.GetMediaBlobAsync(mediaId, ct);
        return blob is null ? NotFound() : File(blob.Value.Data, blob.Value.ContentType);
    }

    [HttpGet("media/by-key")]
    [AllowAnonymous]
    public async Task<IActionResult> GetMediaBlobByKey([FromQuery] string key, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key)) return BadRequest();
        var blob = await db.GetMediaBlobByKeyAsync(key, ct);
        return blob is null ? NotFound() : File(blob.Value.Data, blob.Value.ContentType);
    }

    [HttpGet("custom-trails")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CustomTrailContractDto>>> GetCustomTrails(CancellationToken ct) =>
        Ok(await db.GetCustomTrailsAsync(TryGetUserId(), ct));

    [HttpGet("custom-trails/{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<CustomTrailContractDto>> GetCustomTrail(Guid id, CancellationToken ct)
    {
        var trail = await db.GetCustomTrailAsync(id, TryGetUserId(), ct);
        return trail is null ? NotFound() : Ok(trail);
    }

    [HttpPost("custom-trails")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    public async Task<ActionResult<CustomTrailContractDto>> CreateCustomTrail(
        [FromBody] SaveCustomTrailRequest request, CancellationToken ct)
    {
        if (TryGetUserId() is not Guid userId) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Coordinates is not { Length: >= 2 })
            return BadRequest(new ProblemDetails { Title = "Valid name and at least two coordinates are required." });

        try
        {
            var created = await db.CreateCustomTrailAsync(userId, request, ct);
            return Created($"api/v1/custom-trails/{created.Id}", created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = ex.Message });
        }
    }

    [HttpPut("custom-trails/{id:guid}")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    public async Task<ActionResult<CustomTrailContractDto>> UpdateCustomTrail(
        Guid id, [FromBody] UpdateCustomTrailRequest request, CancellationToken ct)
    {
        if (TryGetUserId() is not Guid userId) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new ProblemDetails { Title = "Trail name is required." });

        var (found, forbidden, updated) = await db.UpdateCustomTrailAsync(id, userId, request, ct);
        if (!found) return NotFound();
        if (forbidden) return Forbid();
        return Ok(updated);
    }

    [HttpDelete("custom-trails/{id:guid}")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    public async Task<IActionResult> DeleteCustomTrail(Guid id, CancellationToken ct)
    {
        if (TryGetUserId() is not Guid userId) return Unauthorized();
        var (found, forbidden) = await db.DeleteCustomTrailAsync(id, userId, ct);
        if (!found) return NotFound();
        if (forbidden) return Forbid();
        return NoContent();
    }

    [HttpDelete("custom-trails")]
    [Authorize(Roles = EndUserAndStaffRoles)]
    public async Task<IActionResult> ClearCustomTrails(CancellationToken ct)
    {
        if (TryGetUserId() is not Guid userId) return Unauthorized();
        await db.ClearCustomTrailsAsync(userId, ct);
        return NoContent();
    }

    private static async Task<List<(byte[] Bytes, string? FileName, string ContentType)>> ReadUploadsAsync(
        List<IFormFile> files, CancellationToken ct)
    {
        var list = new List<(byte[], string?, string)>();
        foreach (var file in files)
        {
            if (file.Length == 0) continue;
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms, ct);
            list.Add((ms.ToArray(), file.FileName, string.IsNullOrWhiteSpace(file.ContentType) ? "image/jpeg" : file.ContentType));
        }
        return list;
    }
}
