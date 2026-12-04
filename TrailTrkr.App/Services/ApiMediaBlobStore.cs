using System.Collections.Concurrent;
using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Services;

public sealed class ApiMediaBlobStore(TrailApiClient api) : IMediaBlobStore
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private readonly ConcurrentDictionary<string, string> _dataUrlCache = new(StringComparer.Ordinal);

    public Task<ObservationMediaDto> SavePhotoBlobAsync(
        Guid observationId,
        byte[] blobData,
        string? originalFileName,
        string contentType,
        CancellationToken ct = default) =>
        throw new NotSupportedException("Photos are uploaded directly to TrailTrkr.Api via multipart submission.");

    public Task<byte[]?> ReadBlobAsync(string objectKey, CancellationToken ct = default) =>
        api.GetMediaBytesByObjectKeyAsync(objectKey, ct);

    public async Task<string?> GetPreviewDataUrlAsync(string objectKey, string contentType, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(objectKey)) return null;
        if (_dataUrlCache.TryGetValue(objectKey, out var cached))
            return cached;

        var bytes = await ReadBlobAsync(objectKey, ct);
        if (bytes is null || bytes.Length == 0) return null;

        var mime = string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType;
        var url = $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
        _dataUrlCache[objectKey] = url;
        return url;
    }

    public Task DeleteBlobAsync(string objectKey, CancellationToken ct = default)
    {
        _dataUrlCache.TryRemove(objectKey, out _);
        return Task.CompletedTask;
    }
}
