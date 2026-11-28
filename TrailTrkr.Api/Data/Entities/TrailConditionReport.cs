namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Represents the condition-specific information associated
/// with a community-submitted trail condition report.
/// Common report information, including the associated trail,
/// is maintained within the parent Report entity.
/// </summary>
public class TrailConditionReport
{
    // Shared primary key and foreign key
    public Guid ReportId { get; set; }

    // Condition classification

    /// <summary>
    /// Reference to the classification of the reported
    /// trail condition.
    /// </summary>
    public Guid ConditionTypeId { get; set; }

    // Condition information

    /// <summary>
    /// User-provided description of the specific observed
    /// trail condition, independent of the general
    /// condition classification description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Optional date and time at which the trail condition
    /// was observed, expressed in UTC and independent
    /// of the report submission time.
    /// </summary>
    public DateTime? ObservedAt { get; set; }

    // Navigation properties

    /// <summary>
    /// Parent report containing common report information.
    /// For a trail condition report, the parent report
    /// must have the appropriate report type and reference
    /// an associated trail.
    /// </summary>
    public Report Report { get; set; } = null!;

    public ConditionType ConditionType { get; set; } = null!;
}