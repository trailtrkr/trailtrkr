namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Represents metadata for a media file associated with
/// a wildlife observation. The actual file is maintained
/// in external object storage.
/// </summary>
public class ObservationMedia
{
    // Primary key
    public Guid Id { get; set; } = Guid.NewGuid();

    // Foreign key
    public Guid ObservationId { get; set; }

    // Object storage reference

    /// <summary>
    /// Unique object identifier within the configured
    /// storage bucket. Does not contain a temporary
    /// signed URL or access credentials.
    /// </summary>
    public string ObjectKey { get; set; } = string.Empty;

    // File metadata
    public string? OriginalFileName { get; set; }

    /// <summary>
    /// Validated MIME type of the stored media object.
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Size of the stored media object in bytes.
    /// </summary>
    public long FileSizeBytes { get; set; }

    // Upload metadata

    /// <summary>
    /// Date and time at which the media object was
    /// uploaded, expressed in UTC.
    /// </summary>
    public DateTime UploadedAt { get; set; }
        = DateTime.UtcNow;

    // Navigation property
    public WildlifeObservation WildlifeObservation { get; set; }
        = null!;
}