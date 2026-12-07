namespace TrailTrkr.Shared.Navigation;

public enum TurnDirection
{
    Depart,
    Straight,
    SlightRight,
    Right,
    SharpRight,
    UTurn,
    SharpLeft,
    Left,
    SlightLeft,
    Arrive
}

public sealed record NavigationStep(
    int Index,
    int RouteCoordinateIndex,
    TurnDirection Direction,
    string Instruction,
    double[] Coordinate,
    double DistanceFromPreviousMeters,
    double CumulativeDistanceMeters);

/// <summary>
/// Shared route geometry and turn-by-turn step builder used by both the web portal
/// (official trail editor preview) and the mobile app (live hike navigation).
/// Coordinates are ordered [longitude, latitude] in WGS84 (SRID 4326).
/// </summary>
public static class TrailRouteBuilder
{
    private const double EarthRadiusMeters = 6_371_000.0;
    private const double MinSegmentMeters = 12.0;

    public static IReadOnlyList<NavigationStep> BuildSteps(string trailName, IReadOnlyList<double[]> coordinates)
    {
        if (coordinates.Count < 2) return [];

        // Filter out micro-segments while preserving original route indices.
        var sampled = new List<(int RouteIndex, double[] Coord)> { (0, coordinates[0]) };
        for (int i = 1; i < coordinates.Count - 1; i++)
        {
            var prev = sampled[^1].Coord;
            if (HaversineMeters(prev[0], prev[1], coordinates[i][0], coordinates[i][1]) >= MinSegmentMeters)
                sampled.Add((i, coordinates[i]));
        }
        sampled.Add((coordinates.Count - 1, coordinates[^1]));

        if (sampled.Count < 2) return [];

        var steps = new List<NavigationStep>();
        double cumulativeMeters = 0;

        var startBearing = BearingDegrees(
            sampled[0].Coord[0], sampled[0].Coord[1],
            sampled[1].Coord[0], sampled[1].Coord[1]);

        steps.Add(new NavigationStep(
            Index: 0,
            RouteCoordinateIndex: sampled[0].RouteIndex,
            Direction: TurnDirection.Depart,
            Instruction: $"Head {CompassDirection(startBearing)} on {trailName}",
            Coordinate: sampled[0].Coord,
            DistanceFromPreviousMeters: 0,
            CumulativeDistanceMeters: 0));

        double distanceSinceLastStep = 0;

        for (int i = 1; i < sampled.Count - 1; i++)
        {
            var prev = sampled[i - 1].Coord;
            var curr = sampled[i].Coord;
            var next = sampled[i + 1].Coord;

            var legDist = HaversineMeters(prev[0], prev[1], curr[0], curr[1]);
            distanceSinceLastStep += legDist;
            cumulativeMeters += legDist;

            var inBearing = BearingDegrees(prev[0], prev[1], curr[0], curr[1]);
            var outBearing = BearingDegrees(curr[0], curr[1], next[0], next[1]);
            var delta = NormalizeAngle(outBearing - inBearing);
            var turn = ClassifyTurn(delta);

            if (turn == TurnDirection.Straight)
                continue;

            steps.Add(new NavigationStep(
                Index: steps.Count,
                RouteCoordinateIndex: sampled[i].RouteIndex,
                Direction: turn,
                Instruction: FormatTurnInstruction(turn, outBearing),
                Coordinate: curr,
                DistanceFromPreviousMeters: distanceSinceLastStep,
                CumulativeDistanceMeters: cumulativeMeters));

            distanceSinceLastStep = 0;
        }

        var finalLeg = HaversineMeters(
            sampled[^2].Coord[0], sampled[^2].Coord[1],
            sampled[^1].Coord[0], sampled[^1].Coord[1]);
        distanceSinceLastStep += finalLeg;
        cumulativeMeters += finalLeg;

        steps.Add(new NavigationStep(
            Index: steps.Count,
            RouteCoordinateIndex: sampled[^1].RouteIndex,
            Direction: TurnDirection.Arrive,
            Instruction: $"Arrive at {trailName} finish",
            Coordinate: sampled[^1].Coord,
            DistanceFromPreviousMeters: distanceSinceLastStep,
            CumulativeDistanceMeters: cumulativeMeters));

        return steps;
    }

    public static double MeasureMiles(IReadOnlyList<double[]> coordinates)
    {
        if (coordinates.Count < 2) return 0;
        double meters = 0;
        for (int i = 1; i < coordinates.Count; i++)
            meters += HaversineMeters(coordinates[i - 1][0], coordinates[i - 1][1], coordinates[i][0], coordinates[i][1]);
        return meters / 1609.344;
    }

    public static string FormatShortDistance(double meters, bool useMetric)
    {
        if (useMetric)
        {
            return meters >= 1000
                ? $"{meters / 1000.0:0.00} km"
                : $"{Math.Max(5, (int)(Math.Round(meters / 5.0) * 5))} m";
        }

        var feet = meters * 3.28084;
        if (feet < 1000)
            return $"{Math.Max(10, (int)(Math.Round(feet / 10.0) * 10))} ft";

        return $"{meters / 1609.344:0.00} mi";
    }

    public static double HaversineMeters(double lon1, double lat1, double lon2, double lat2)
    {
        const double rad = Math.PI / 180.0;
        var dLat = (lat2 - lat1) * rad;
        var dLon = (lon2 - lon1) * rad;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(lat1 * rad) * Math.Cos(lat2 * rad)
                * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusMeters * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
    }

    public static double BearingDegrees(double lon1, double lat1, double lon2, double lat2)
    {
        const double rad = Math.PI / 180.0;
        var phi1 = lat1 * rad;
        var phi2 = lat2 * rad;
        var dLon = (lon2 - lon1) * rad;

        var y = Math.Sin(dLon) * Math.Cos(phi2);
        var x = Math.Cos(phi1) * Math.Sin(phi2)
                - Math.Sin(phi1) * Math.Cos(phi2) * Math.Cos(dLon);
        return (Math.Atan2(y, x) * (180.0 / Math.PI) + 360.0) % 360.0;
    }

    public static string CompassDirection(double bearing)
    {
        string[] dirs = ["north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest"];
        var index = (int)Math.Round(((bearing % 360) + 360) % 360 / 45.0) % 8;
        return dirs[index];
    }

    private static double NormalizeAngle(double angle)
    {
        while (angle <= -180) angle += 360;
        while (angle > 180) angle -= 360;
        return angle;
    }

    private static TurnDirection ClassifyTurn(double delta)
    {
        var abs = Math.Abs(delta);
        if (abs < 22) return TurnDirection.Straight;
        if (abs < 55) return delta > 0 ? TurnDirection.SlightRight : TurnDirection.SlightLeft;
        if (abs < 125) return delta > 0 ? TurnDirection.Right : TurnDirection.Left;
        if (abs < 165) return delta > 0 ? TurnDirection.SharpRight : TurnDirection.SharpLeft;
        return TurnDirection.UTurn;
    }

    private static string FormatTurnInstruction(TurnDirection direction, double outBearing)
    {
        var dir = CompassDirection(outBearing);
        return direction switch
        {
            TurnDirection.SlightRight => $"Bear slight right ({dir})",
            TurnDirection.Right => $"Turn right ({dir})",
            TurnDirection.SharpRight => $"Take a sharp right ({dir})",
            TurnDirection.SlightLeft => $"Bear slight left ({dir})",
            TurnDirection.Left => $"Turn left ({dir})",
            TurnDirection.SharpLeft => $"Take a sharp left ({dir})",
            TurnDirection.UTurn => $"Make a U-turn ({dir})",
            _ => $"Continue straight ({dir})"
        };
    }
}
