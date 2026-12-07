using System.Text.Json.Serialization;

namespace TrailTrkr.Shared.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TrailDifficultyLevel
{
    Easy = 0,
    Moderate = 1,
    Hard = 2,
    Expert = 3
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReportVisibility
{
    Public = 0,
    Private = 1
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OfficialNoticeType
{
    Advisory = 0,
    Maintenance = 1,
    Hazard = 2,
    Seasonal = 3,
    Closure = 4
}

public static class TrailTrkrRoles
{
    public const string TrailUser = "TrailUser";
    public const string Reviewer = "Reviewer";
    public const string Scientist = "Scientist";
    public const string Admin = "Admin";
    public const string City = "City";

    public static readonly string[] All = [TrailUser, Reviewer, Scientist, Admin, City];

    // Comma-separated role lists for [Authorize(Roles = ...)] and AuthorizeView.
    // Admin may do everything; Reviewer and Scientist keep separate duties.
    public const string ReviewAccess = Reviewer + "," + Admin;
    public const string AnalysisAccess = Scientist + "," + Admin;
    public const string CityAccess = City + "," + Admin;
}

/// <summary>The trail source that City accounts publish official trails under (seeded).</summary>
public static class TrailSources
{
    public static readonly Guid City = Guid.Parse("12000000-0000-0000-0000-000000000002");

    /// <summary>External id of the catalog copy of a promoted community trail, so it is promoted only once.</summary>
    public static string CommunityExternalId(Guid customTrailId) => $"community-{customTrailId:D}";

    /// <summary>Whether a catalog trail is the copy of a promoted community trail.</summary>
    public static bool IsCommunityCopy(string? externalTrailId) =>
        externalTrailId?.StartsWith("community-", StringComparison.Ordinal) == true;
}

public static class ReportTypeCodes
{
    public const string WildlifeObservation = "WILDLIFE_OBSERVATION";
    public const string TrailCondition = "TRAIL_CONDITION";
}

public static class ReportStatusCodes
{
    public const string Unreviewed = "UNREVIEWED";
    public const string Verified = "VERIFIED";
    public const string Rejected = "REJECTED";
}

public static class ConditionTypeCodes
{
    public const string Obstruction = "OBSTRUCTION";
    public const string Flooding = "FLOODING";
    public const string Erosion = "EROSION";
    public const string SurfaceDamage = "SURFACE_DAMAGE";
    public const string InfrastructureDamage = "INFRASTRUCTURE_DAMAGE";
    public const string HazardousCondition = "HAZARDOUS_CONDITION";
    public const string Other = "OTHER";
}

/// <summary>WGS84 point (SRID 4326).</summary>
public sealed record GeoPointDto(double Latitude, double Longitude)
{
    public bool IsValid() =>
        double.IsFinite(Latitude) && double.IsFinite(Longitude)
        && Latitude is >= -90 and <= 90
        && Longitude is >= -180 and <= 180;
}

/// <summary>WGS84 LineString (SRID 4326), coordinates ordered [longitude, latitude].</summary>
public sealed record GeoLineStringDto(double[][] Coordinates);

public sealed record TrailSourceDto(
    Guid Id,
    string Name,
    string? WebsiteUrl);

public sealed record TrailContractDto(
    Guid Id,
    Guid? TrailSourceId,
    string? ExternalTrailId,
    string Name,
    string? Description,
    decimal? LengthMiles,
    TrailDifficultyLevel Difficulty,
    GeoPointDto Trailhead,
    GeoLineStringDto? Path,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public string Slug { get; init; } = string.Empty;
    public string? ParkOrRegion { get; init; }
    public int ElevationGainFeet { get; init; }
    public int EstimatedDurationMinutes { get; init; } = 60;
    public int ConditionStatus { get; init; }
    public double Rating { get; init; } = 4.5;
    public int ReviewCount { get; init; }
    public string[] Tags { get; init; } = [];
    public bool IsOfficial { get; init; } = true;
    public bool IsSaved { get; init; }
}

public sealed record ReportTypeDto(
    Guid Id,
    string Code,
    string Name,
    string? Description);

public sealed record ReportStatusDto(
    Guid Id,
    string Code,
    string Name,
    string? Description);

public sealed record ConditionTypeDto(
    Guid Id,
    string Code,
    string Name,
    string? Description);

public sealed record SpeciesDto(
    Guid Id,
    string ScientificName,
    string? CommonName,
    string? TaxonomicGroup,
    string? Description,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record ObservationMediaDto(
    Guid Id,
    Guid ObservationId,
    string ObjectKey,
    string? OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    DateTime UploadedAt);

public sealed record WildlifeObservationDto(
    Guid ReportId,
    Guid? SpeciesId,
    string? TentativeSpeciesName,
    int? Count,
    DateTime ObservedAt,
    string? Notes,
    bool IsSensitive,
    bool IsInvasive,
    SpeciesDto? Species,
    IReadOnlyList<ObservationMediaDto> Media);

public sealed record TrailConditionReportDto(
    Guid ReportId,
    Guid ConditionTypeId,
    string Description,
    DateTime? ObservedAt,
    ConditionTypeDto? ConditionType,
    IReadOnlyList<ObservationMediaDto> Media);

public sealed record ReportReviewDto(
    Guid Id,
    Guid ReportId,
    Guid ReviewerId,
    string? ReviewerDisplayName,
    Guid PreviousStatusId,
    Guid NewStatusId,
    int ReviewSequence,
    string? Comments,
    DateTime ReviewedAt);

public sealed record ReportDto(
    Guid Id,
    Guid SubmittedById,
    string? SubmittedByDisplayName,
    Guid ReportTypeId,
    string ReportTypeCode,
    Guid ReportStatusId,
    string ReportStatusCode,
    Guid? TrailId,
    GeoPointDto Location,
    DateTime SubmittedAt,
    DateTime UpdatedAt,
    ReportVisibility Visibility,
    bool IsAnonymous,
    Guid SubmissionRequestId,
    uint Version,
    WildlifeObservationDto? WildlifeObservation,
    TrailConditionReportDto? TrailConditionReport,
    IReadOnlyList<ReportReviewDto> Reviews);

public sealed record OfficialTrailNoticeDto(
    Guid Id,
    Guid TrailId,
    Guid PublishedById,
    string? PublishedByDisplayName,
    OfficialNoticeType NoticeType,
    string Title,
    string Description,
    DateTime EffectiveFrom,
    DateTime? EffectiveUntil,
    DateTime PublishedAt,
    DateTime UpdatedAt,
    DateTime? WithdrawnAt,
    uint Version);

public sealed record SafetyFactorDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    decimal DefaultWeight,
    bool IsEnabled,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    uint Version);

public sealed record TrailSafetyAssessmentFactorDto(
    Guid AssessmentId,
    Guid SafetyFactorId,
    string? FactorCode,
    string? FactorName,
    decimal FactorValue,
    decimal WeightUsed,
    decimal Contribution);

public sealed record TrailSafetyAssessmentDto(
    Guid Id,
    Guid TrailId,
    decimal? Score,
    string AlgorithmVersion,
    DateTime AssessedAt,
    IReadOnlyList<TrailSafetyAssessmentFactorDto> Factors);

public sealed record UserSummaryDto(
    Guid Id,
    string DisplayName,
    string UserName,
    string Email,
    DateTime CreatedAt);

public sealed record CreateWildlifeObservationRequest(
    Guid SubmissionRequestId,
    Guid? TrailId,
    Guid? SpeciesId,
    string? TentativeSpeciesName,
    int? Count,
    DateTime ObservedAt,
    GeoPointDto Location,
    string? Notes,
    ReportVisibility Visibility,
    bool IsAnonymous,
    bool IsSensitive = false,
    bool IsInvasive = false);

public sealed record CreateTrailConditionRequest(
    Guid SubmissionRequestId,
    Guid TrailId,
    Guid ConditionTypeId,
    string Description,
    GeoPointDto Location,
    DateTime? ObservedAt,
    ReportVisibility Visibility,
    bool IsAnonymous);

public sealed record ReviewReportDetailsUpdate(
    Guid? TrailId,
    GeoPointDto? Location,
    ReportVisibility Visibility,
    Guid? SpeciesId,
    string? TentativeSpeciesName,
    int? Count,
    DateTime? ObservedAt,
    string? Notes,
    bool IsSensitive,
    bool IsInvasive,
    Guid? ConditionTypeId,
    string? ConditionDescription);

public sealed record SubmitReviewDecisionRequest(
    Guid NewStatusId,
    string? Comments,
    uint ExpectedVersion,
    ReviewReportDetailsUpdate? Details = null);

public sealed record ReportSubmissionResult(
    Guid ReportId,
    Guid ReportStatusId,
    string StatusCode,
    uint Version);

public sealed record BookmarkToggleResult(bool IsSaved);

public sealed record CustomTrailContractDto(
    Guid Id,
    Guid OwnerUserId,
    string Name,
    string? Description,
    string? ParkOrRegion,
    double LengthMiles,
    TrailDifficultyLevel? Difficulty,
    int? ElevationGainFeet,
    int? EstimatedDurationMinutes,
    bool IsShared,
    string[] Tags,
    double[][] Coordinates,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record SaveCustomTrailRequest(
    string Name,
    double[][] Coordinates,
    bool IsShared = false,
    string? Description = null,
    string[]? Tags = null);

public sealed record UpdateCustomTrailRequest(
    string Name,
    bool IsShared,
    string? Description,
    string? ParkOrRegion,
    TrailDifficultyLevel? Difficulty,
    int? ElevationGainFeet,
    int? EstimatedDurationMinutes,
    string[] Tags);

/// <summary>Details a City account enters for an official trail. The catalog shows the trailhead; a path enables turn-by-turn navigation.</summary>
public sealed record CityTrailRequest(
    string Name,
    string? Description,
    string? ParkOrRegion,
    TrailDifficultyLevel Difficulty,
    decimal? LengthMiles,
    int? ElevationGainFeet,
    int? EstimatedDurationMinutes,
    GeoPointDto Trailhead,
    string[]? Tags = null,
    GeoLineStringDto? Path = null);

public sealed record HikeActivityDto(
    string Id,
    string? TrailId,
    string TrailName,
    DateTime StartTime,
    DateTime? EndTime,
    int ElapsedSeconds,
    double DistanceMiles,
    int ElevationGainFeet,
    string Notes);

public sealed record RegisterRequest(
    string Email,
    string DisplayName,
    string Password);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record AuthenticatedUserDto(
    Guid Id,
    string DisplayName,
    string UserName,
    string Email,
    string[] Roles,
    DateTime CreatedAt);

public sealed record AuthTokenResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    AuthenticatedUserDto User);

/// <summary>The complete set of roles a user should have; replaces their current roles.</summary>
public sealed record UpdateUserRolesRequest(
    string[] Roles);

/// <summary>Preset trail condition or phenomenon type shown in the mobile report form.</summary>
public sealed record ConditionTypeRequest(
    string Code,
    string Name,
    string? Description);

/// <summary>Flora, fauna, or fungi species tag shown in the mobile discovery form.</summary>
public sealed record SpeciesRequest(
    string ScientificName,
    string? CommonName,
    string? TaxonomicGroup,
    string? Description);
