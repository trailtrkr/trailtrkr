namespace TrailTrkr.Api.Services;

/// <summary>Keeps photos on the API machine's disk, under one root folder.</summary>
public sealed class LocalDiskMediaStore(string root) : IMediaStore
{
    public async Task SaveAsync(string objectKey, byte[] data, string contentType, CancellationToken ct)
    {
        var path = ResolveSafePath(objectKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, data, ct);
    }

    public async Task<byte[]?> ReadAsync(string objectKey, CancellationToken ct)
    {
        var path = ResolveSafePath(objectKey);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, ct) : null;
    }

    public Task DeleteAsync(string objectKey, CancellationToken ct)
    {
        File.Delete(ResolveSafePath(objectKey));
        return Task.CompletedTask;
    }

    // The trailing separator stops a key like "../media-store2/x" passing as inside the root.
    private string ResolveSafePath(string objectKey)
    {
        var fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar;
        var combined = Path.GetFullPath(Path.Combine(fullRoot, objectKey.Replace('/', Path.DirectorySeparatorChar)));
        if (!combined.StartsWith(fullRoot, StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid media object key.");
        return combined;
    }
}
