using NetTopologySuite.Geometries;
using TrailTrkr.Api.Data.Enums;
using TrailTrkr.Api.Identity;

namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Represents the common information shared by wildlife
/// observations and trail condition reports.
/// Each completed report must have exactly one subtype
/// consistent with its report type classification.
/// </summary>
public class Report
{
    // Primary key
    public Guid Id { get; set; } = Guid.NewGuid();

    // Foreign keys

    /// <summary>
    /// Identifies the account that originally submitted
    /// the report, independently of its public visibility
    /// or anonymity settings.
    /// </summary>
    public Guid SubmittedById { get; set; }

    /// <summary>
    /// Identifies the report classification and determines
    /// which report subtype must be associated with it.
    /// </summary>
    public Guid ReportTypeId { get; set; }

    /// <summary>
    /// Identifies the current review status of the report.
    /// Review decisions that change this status must be
    /// persisted consistently with the corresponding
    /// review history within the same transaction.
    /// </summary>
    public Guid ReportStatusId { get; set; }

    /// <summary>
    /// Identifies the associated recreational trail.
    /// Required for trail condition reports but optional
    /// for wildlife observations.
    /// </summary>
    public Guid? TrailId { get; set; }

    // Spatial information

    /// <summary>
    /// Geographic location associated with the report,
    /// represented using SRID 4326 with longitude as X
    /// and latitude as Y.
    /// </summary>
    public Point Location { get; set; } = null!;

    // Report metadata

    /// <summary>
    /// Date and time at which the report was submitted,
    /// expressed in UTC and maintained independently
    /// of the actual observation time.
    /// </summary>
    public DateTime SubmittedAt { get; set; }
        = DateTime.UtcNow;

    /// <summary>
    /// Date and time of the most recent report modification,
    /// expressed in UTC. Must be maintained by the
    /// application when the report is modified.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
        = DateTime.UtcNow;

    // Privacy settings

    /// <summary>
    /// Determines the intended visibility of the report.
    /// Disclosure remains subject to authorization,
    /// review status, and applicable privacy requirements.
    /// </summary>
    public ReportVisibility Visibility { get; set; }
        = ReportVisibility.Private;

    /// <summary>
    /// Indicates whether the submitting user's identity
    /// should be concealed in community-facing report
    /// information. Does not remove the internal
    /// relationship to the submitting account.
    /// </summary>
    public bool IsAnonymous { get; set; } = false;

    // Duplicate submission protection

    /// <summary>
    /// Identifies the original submission request for
    /// user-scoped idempotency protection.
    /// Must be assigned a nonempty identifier before
    /// persistence and reused when retrying the same
    /// submission request.
    /// </summary>
    public Guid SubmissionRequestId { get; set; }

    // Navigation properties
    public ApplicationUser SubmittedBy { get; set; } = null!;

    public ReportType ReportType { get; set; } = null!;

    public ReportStatus ReportStatus { get; set; } = null!;

    public Trail? Trail { get; set; }

    // Report subtype navigation properties

    /// <summary>
    /// Wildlife-specific information associated with
    /// a wildlife observation report.
    /// Mutually exclusive with TrailConditionReport.
    /// </summary>
    public WildlifeObservation? WildlifeObservation { get; set; }

    /// <summary>
    /// Condition-specific information associated with
    /// a trail condition report.
    /// Mutually exclusive with WildlifeObservation.
    /// </summary>
    public TrailConditionReport? TrailConditionReport { get; set; }

    // Review history

    /// <summary>
    /// Historical review decisions associated with
    /// the report, maintained independently of its
    /// current review status.
    /// </summary>
    public ICollection<ReportReview> Reviews
        { get; set; } = new List<ReportReview>();
}