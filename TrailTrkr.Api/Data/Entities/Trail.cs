using NetTopologySuite.Geometries;
using TrailTrkr.Api.Data.Enums;
using TrailTrkr.Api.Identity;

namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Represents a recreational trail, including its descriptive
/// information, geographic location, and spatial path.
/// </summary>
public class Trail
{
    // Primary key
    public Guid Id { get; set; } = Guid.NewGuid();

    // External data source
    // Both identifiers should be populated together
    // or remain null for locally maintained trails.
    public Guid? TrailSourceId { get; set; }

    public string? ExternalTrailId { get; set; }

    // Ownership and sharing for user-created custom trails
    public Guid? OwnerUserId { get; set; }

    public bool IsShared { get; set; }

    // Descriptive information
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? ParkOrRegion { get; set; }

    public int? ElevationGainFeet { get; set; }

    public int? EstimatedDurationMinutes { get; set; }

    public string[] Tags { get; set; } = [];

    /// <summary>
    /// Provider-reported or independently established trail
    /// length in miles, rather than a derived geometry length.
    /// </summary>
    public decimal? LengthMiles { get; set; }

    public TrailDifficulty Difficulty { get; set; }
        = TrailDifficulty.Unknown;

    // Spatial information

    /// <summary>
    /// Designated trail access point, which may differ
    /// from the starting coordinate of the trail path.
    /// </summary>
    public Point Trailhead { get; set; } = null!;

    /// <summary>
    /// Optional spatial representation of the trail route.
    /// </summary>
    public LineString? Path { get; set; }

    // Record metadata
    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; }
        = DateTime.UtcNow;

    // Navigation properties
    public TrailSource? TrailSource { get; set; }

    public ApplicationUser? OwnerUser { get; set; }

    public ICollection<OfficialTrailNotice> OfficialNotices
        { get; set; } = new List<OfficialTrailNotice>();

    public ICollection<TrailSafetyAssessment> SafetyAssessments
        { get; set; } = new List<TrailSafetyAssessment>();
}