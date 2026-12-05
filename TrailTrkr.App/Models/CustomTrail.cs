using System.Text.Json.Serialization;

namespace TrailTrkr.App.Models;

public sealed record CustomTrailProperties(string Name, DateTimeOffset CreatedAt, double LengthMiles)
{
    public bool IsShared { get; init; }
    public string? Description { get; init; }
    public string? ParkOrRegion { get; init; }
    public TrailDifficulty? Difficulty { get; init; }
    public int? ElevationGainFeet { get; init; }
    public int? EstimatedDurationMinutes { get; init; }
    public string[] Tags { get; init; } = [];
}

public sealed record TrailLineString(double[][] Coordinates)
{
    public string Type { get; init; } = "LineString";

    internal static bool IsValidPath(double[][]? path) =>
        path is { Length: >= 2 }
        && path.All(p => p is [>= -180 and <= 180, >= -90 and <= 90])
        && path.Skip(1).Any(p => p[0] != path[0][0] || p[1] != path[0][1]);

    public static double MeasureMiles(IReadOnlyList<double[]> path)
    {
        const double earthRadiusMiles = 3958.7613;
        const double radians = Math.PI / 180;
        double distance = 0;
        for (int i = 1; i < path.Count; i++)
        {
            var previous = path[i - 1];
            var current = path[i];
            var sinLat = Math.Sin((current[1] - previous[1]) * radians / 2);
            var sinLon = Math.Sin((current[0] - previous[0]) * radians / 2);
            var a = sinLat * sinLat + Math.Cos(previous[1] * radians)
                * Math.Cos(current[1] * radians) * sinLon * sinLon;
            distance += 2 * earthRadiusMiles * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
        }
        return distance;
    }
}

public sealed record CustomTrail(Guid Id, CustomTrailProperties Properties, TrailLineString Geometry)
{
    public string Type { get; init; } = "Feature";
}

public sealed record CustomTrailCollection(List<CustomTrail> Features)
{
    public string Type { get; init; } = "FeatureCollection";
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(CustomTrailCollection))]
internal partial class TrailJsonContext : JsonSerializerContext;
