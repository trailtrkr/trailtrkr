namespace TrailTrkr.App.Models;

public sealed record GeoPosition(
    double Latitude,
    double Longitude,
    double? AltitudeMeters,
    double? CourseDegrees,
    double? AccuracyMeters,
    DateTimeOffset Timestamp);
