namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Represents an external provider from which trail
/// information is obtained.
/// </summary>
public class TrailSource
{
    // Primary key
    public Guid Id { get; set; } = Guid.NewGuid();

    // Provider information
    public string Name { get; set; } = string.Empty;

    public string? WebsiteUrl { get; set; }

    // Navigation property
    public ICollection<Trail> Trails { get; set; }
        = new List<Trail>();
}