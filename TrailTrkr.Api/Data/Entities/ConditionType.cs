namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Defines a category of trail condition that can
/// be reported by a trail user.
/// </summary>
public class ConditionType
{
    // Primary key
    public Guid Id { get; set; } = Guid.NewGuid();

    // Classification information

    /// <summary>
    /// Unique, stable identifier for the condition
    /// classification, independent of its display name.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable name of the condition classification.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional description of the general condition
    /// classification rather than an individual occurrence.
    /// </summary>
    public string? Description { get; set; }

    // Navigation property
    public ICollection<TrailConditionReport> TrailConditionReports
        { get; set; } = new List<TrailConditionReport>();
}