using TrailTrkr.App.Models;

namespace TrailTrkr.App.DTOs;

// GeoJSON positions are ordered [longitude, latitude].
public sealed record CreateCustomTrailDto(
    string Name,
    double[][] Coordinates,
    bool IsShared = false,
    string? Description = null,
    string[]? Tags = null);

public sealed record UpdateCustomTrailDto(
    Guid Id,
    string Name,
    bool IsShared,
    string? Description,
    string? ParkOrRegion,
    TrailDifficulty? Difficulty,
    int? ElevationGainFeet,
    int? EstimatedDurationMinutes,
    string[] Tags);
