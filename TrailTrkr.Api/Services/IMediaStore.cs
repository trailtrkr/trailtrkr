namespace TrailTrkr.Api.Services;

/// <summary>
/// Where report photo files live. The database keeps one observation_media row per photo,
/// and the row's object key names the file in this store.
/// </summary>
public interface IMediaStore
{
    Task SaveAsync(string objectKey, byte[] data, string contentType, CancellationToken ct);

    /// <summary>The file's bytes, or null if the store has no file under that key.</summary>
    Task<byte[]?> ReadAsync(string objectKey, CancellationToken ct);

    Task DeleteAsync(string objectKey, CancellationToken ct);
}
