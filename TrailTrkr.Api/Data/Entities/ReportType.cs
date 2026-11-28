namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Defines a category of report supported by the system,
/// independently of its review status.
/// </summary>
public class ReportType
{
    // Primary key
    public Guid Id { get; set; } = Guid.NewGuid();

    // Classification information
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    // Navigation property
    public ICollection<Report> Reports { get; set; }
        = new List<Report>();
}