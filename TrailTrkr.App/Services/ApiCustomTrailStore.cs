using TrailTrkr.App.Models;
using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Services;

public interface ICustomTrailStore
{
    Task<IReadOnlyList<CustomTrail>> ListAsync();
    Task<CustomTrail> AddAsync(CustomTrail trail);
    Task<CustomTrail> UpdateAsync(CustomTrail trail);
    Task DeleteAsync(Guid id);
    Task ClearAsync();
}

public sealed class ApiCustomTrailStore(TrailApiClient api) : ICustomTrailStore
{
    public async Task<IReadOnlyList<CustomTrail>> ListAsync()
    {
        var list = await api.GetCustomTrailsAsync();
        return list.Select(MapToModel).ToList();
    }

    public async Task<CustomTrail> AddAsync(CustomTrail trail)
    {
        var created = await api.CreateCustomTrailAsync(new SaveCustomTrailRequest(
            Name: trail.Properties.Name,
            Coordinates: trail.Geometry.Coordinates,
            IsShared: trail.Properties.IsShared,
            Description: trail.Properties.Description,
            Tags: trail.Properties.Tags));
        return MapToModel(created);
    }

    public async Task<CustomTrail> UpdateAsync(CustomTrail trail)
    {
        var p = trail.Properties;
        var updated = await api.UpdateCustomTrailAsync(trail.Id, new UpdateCustomTrailRequest(
            Name: p.Name,
            IsShared: p.IsShared,
            Description: p.Description,
            ParkOrRegion: p.ParkOrRegion,
            Difficulty: p.Difficulty.HasValue ? (TrailDifficultyLevel)(int)p.Difficulty.Value : null,
            ElevationGainFeet: p.ElevationGainFeet,
            EstimatedDurationMinutes: p.EstimatedDurationMinutes,
            Tags: p.Tags ?? []));
        return MapToModel(updated);
    }

    public Task DeleteAsync(Guid id) => api.DeleteCustomTrailAsync(id);
    public Task ClearAsync() => api.ClearCustomTrailsAsync();

    private static CustomTrail MapToModel(CustomTrailContractDto dto)
    {
        var props = new CustomTrailProperties(dto.Name, dto.CreatedAt, dto.LengthMiles)
        {
            IsShared = dto.IsShared,
            Description = dto.Description,
            ParkOrRegion = dto.ParkOrRegion,
            Difficulty = dto.Difficulty.HasValue ? (TrailDifficulty)Math.Clamp((int)dto.Difficulty.Value, 0, 2) : null,
            ElevationGainFeet = dto.ElevationGainFeet,
            EstimatedDurationMinutes = dto.EstimatedDurationMinutes,
            Tags = dto.Tags ?? []
        };
        return new CustomTrail(dto.Id, props, new TrailLineString(dto.Coordinates));
    }
}
