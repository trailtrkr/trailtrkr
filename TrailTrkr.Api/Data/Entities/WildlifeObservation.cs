namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Represents the wildlife-specific information associated
/// with a wildlife observation report.
/// </summary>
public class WildlifeObservation
{
    // Shared primary key and foreign key
    public Guid ReportId { get; set; }

    // Optional species identification

    /// <summary>
    /// Reference to an identified species within the
    /// wildlife reference catalog, when available.
    /// </summary>
    public Guid? SpeciesId { get; set; }

    /// <summary>
    /// Tentative species identification supplied by the user.
    /// Preserved independently of the catalog identification
    /// established during the review process.
    /// </summary>
    public string? TentativeSpeciesName { get; set; }

    // Observation information

    /// <summary>
    /// Number of observed individuals, when known.
    /// A null value indicates an unspecified count.
    /// </summary>
    public int? Count { get; set; }

    /// <summary>
    /// Date and time at which the wildlife was observed,
    /// expressed in UTC and independent of submission time.
    /// </summary>
    public DateTime ObservedAt { get; set; }

    public string? Notes { get; set; }

    // Observation classification

    /// <summary>
    /// Indicates whether the observation requires sensitive
    /// information or location disclosure restrictions.
    /// </summary>
    public bool IsSensitive { get; set; } = false;

    /// <summary>
    /// Indicates whether the observation has been flagged
    /// as invasive within its geographic context.
    /// A false value does not establish that the species
    /// is scientifically confirmed as non-invasive.
    /// </summary>
    public bool IsInvasive { get; set; } = false;

    // Navigation properties
    public Report Report { get; set; } = null!;

    public Species? Species { get; set; }

    public ICollection<ObservationMedia> Media
        { get; set; } = new List<ObservationMedia>();
}