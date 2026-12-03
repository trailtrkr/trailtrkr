using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Services;

/// <summary>
/// Abstraction for storing binary photo blobs (backed locally on-device now;
/// swappable for GCS / AWS S3 signed uploads via TrailTrkr.Api later).
/// </summary>
public interface IMediaBlobStore
{
    Task<ObservationMediaDto> SavePhotoBlobAsync(
        Guid observationId,
        byte[] blobData,
        string? originalFileName,
        string contentType,
        CancellationToken ct = default);

    Task<byte[]?> ReadBlobAsync(string objectKey, CancellationToken ct = default);
    Task<string?> GetPreviewDataUrlAsync(string objectKey, string contentType, CancellationToken ct = default);
    Task DeleteBlobAsync(string objectKey, CancellationToken ct = default);
}
