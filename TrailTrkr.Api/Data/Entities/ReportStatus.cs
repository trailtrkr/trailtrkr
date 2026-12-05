namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Defines a permitted review status shared by all
/// report types supported by the system.
/// </summary>
public class ReportStatus
{
    // Primary key
    public Guid Id { get; set; } = Guid.NewGuid();

    // Status information
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    // Navigation property
    public ICollection<Report> Reports { get; set; }
        = new List<Report>();
}