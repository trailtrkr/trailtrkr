using TrailTrkr.App.DTOs;
using TrailTrkr.App.Models;
using TrailTrkr.App.Services;

namespace TrailTrkr.App.Controllers;

public sealed class CustomTrailsController(ICustomTrailStore store)
{
    public const int MaxNameLength = 100;

    public Task<IReadOnlyList<CustomTrail>> ListAsync() => store.ListAsync();

    public async Task<CustomTrail?> GetByIdAsync(Guid id) =>
        (await store.ListAsync()).FirstOrDefault(t => t.Id == id);

    public async Task<CustomTrail> CreateAsync(CreateCustomTrailDto input)
    {
        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            throw new ArgumentException($"Enter a trail name of 1 to {MaxNameLength} characters.");

        if (!TrailLineString.IsValidPath(input.Coordinates))
            throw new ArgumentException("Place at least two different points on the map.");

        var path = input.Coordinates.Select(point => (double[])point.Clone()).ToArray();
        var tags = NormalizeTags(input.Tags);
        var properties = new CustomTrailProperties(name, DateTimeOffset.UtcNow, TrailLineString.MeasureMiles(path))
        {
            IsShared = input.IsShared,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            Tags = tags
        };
        var trail = new CustomTrail(Guid.NewGuid(), properties, new TrailLineString(path));
        return await store.AddAsync(trail);
    }

    public async Task<CustomTrail> UpdateAsync(UpdateCustomTrailDto input)
    {
        var existing = await GetByIdAsync(input.Id)
            ?? throw new KeyNotFoundException("Custom trail was not found.");

        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            throw new ArgumentException($"Enter a trail name of 1 to {MaxNameLength} characters.");

        if (input.ElevationGainFeet is < 0)
            throw new ArgumentException("Elevation gain cannot be negative.");

        if (input.EstimatedDurationMinutes is <= 0)
            throw new ArgumentException("Estimated duration must be positive or left blank.");

        var updatedProperties = existing.Properties with
        {
            Name = name,
            IsShared = input.IsShared,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            ParkOrRegion = string.IsNullOrWhiteSpace(input.ParkOrRegion) ? null : input.ParkOrRegion.Trim(),
            Difficulty = input.Difficulty,
            ElevationGainFeet = input.ElevationGainFeet,
            EstimatedDurationMinutes = input.EstimatedDurationMinutes,
            Tags = NormalizeTags(input.Tags)
        };

        var updated = existing with { Properties = updatedProperties };
        await store.UpdateAsync(updated);
        return updated;
    }

    public Task DeleteAsync(Guid id) => store.DeleteAsync(id);

    public Task ClearAsync() => store.ClearAsync();

    private static string[] NormalizeTags(IEnumerable<string>? tags) =>
        tags is null
            ? []
            : tags.Select(t => t.Trim())
                  .Where(t => !string.IsNullOrWhiteSpace(t))
                  .Distinct(StringComparer.OrdinalIgnoreCase)
                  .Take(12)
                  .ToArray();
}
