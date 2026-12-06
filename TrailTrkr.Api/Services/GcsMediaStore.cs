using System.Net;
using Google;
using Google.Cloud.Storage.V1;

namespace TrailTrkr.Api.Services;

/// <summary>Keeps photos in a private Google Cloud Storage bucket, signed in with Application Default Credentials.</summary>
public sealed class GcsMediaStore(StorageClient client, string bucket) : IMediaStore
{
    public async Task SaveAsync(string objectKey, byte[] data, string contentType, CancellationToken ct)
    {
        using var stream = new MemoryStream(data);
        await client.UploadObjectAsync(bucket, objectKey, contentType, stream, cancellationToken: ct);
    }

    public async Task<byte[]?> ReadAsync(string objectKey, CancellationToken ct)
    {
        using var stream = new MemoryStream();
        try
        {
            await client.DownloadObjectAsync(bucket, objectKey, stream, cancellationToken: ct);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        return stream.ToArray();
    }

    public async Task DeleteAsync(string objectKey, CancellationToken ct)
    {
        try
        {
            await client.DeleteObjectAsync(bucket, objectKey, cancellationToken: ct);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound) { }
    }
}
