using TrailTrkr.App.Models;

namespace TrailTrkr.App.Services;

public static class TrailNavigator
{
    private const double EarthRadiusMeters = 6_371_000.0;
    private const double MinSegmentMeters = 12.0;
    private const double WaypointArrivalMeters = 22.0;
    private const double OffRouteThresholdMeters = 50.0;

    public static IReadOnlyList<NavigationStep> BuildSteps(string trailName, double[][] coordinates)
    {
        if (coordinates.Length < 2) return [];

        // Filter out micro-segments while preserving original route indices.
        var sampled = new List<(int RouteIndex, double[] Coord)> { (0, coordinates[0]) };
        for (int i = 1; i < coordinates.Length - 1; i++)
        {
            var prev = sampled[^1].Coord;
            if (HaversineMeters(prev[0], prev[1], coordinates[i][0], coordinates[i][1]) >= MinSegmentMeters)
                sampled.Add((i, coordinates[i]));
        }
        sampled.Add((coordinates.Length - 1, coordinates[^1]));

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

    public static NavigationProgress? EvaluateProgress(
        GeoPosition position,
        IReadOnlyList<NavigationStep> steps,
        double[][] route,
        int currentStepIndex,
        bool useMetricUnits)
    {
        if (steps.Count == 0 || route.Length < 2) return null;

        var totalMeters = steps[^1].CumulativeDistanceMeters;
        var (closestSegIndex, distFromRoute, nearestLon, nearestLat) = FindClosestPointOnRoute(
            position.Longitude, position.Latitude, route);

        var isOffRoute = distFromRoute > OffRouteThresholdMeters;
        string? offRouteGuidance = null;
        if (isOffRoute)
        {
            var rejoinBearing = BearingDegrees(position.Longitude, position.Latitude, nearestLon, nearestLat);
            offRouteGuidance = $"Off trail by {FormatShortDistance(distFromRoute, useMetricUnits)} — head {CompassDirection(rejoinBearing)} to rejoin";
        }

        // Advance step index monotonically; avoid skipping to Arrive at a loop trailhead.
        int targetIndex = Math.Clamp(currentStepIndex, 0, steps.Count - 1);
        if (targetIndex == 0 && steps.Count > 1)
            targetIndex = 1;

        while (targetIndex < steps.Count - 1)
        {
            var targetStep = steps[targetIndex];
            var distToTarget = HaversineMeters(
                position.Longitude, position.Latitude,
                targetStep.Coordinate[0], targetStep.Coordinate[1]);

            var passedVertex = !isOffRoute && closestSegIndex >= targetStep.RouteCoordinateIndex;
            if (distToTarget <= WaypointArrivalMeters || passedVertex)
                targetIndex++;
            else
                break;
        }

        bool isArrived = false;
        if (targetIndex == steps.Count - 1)
        {
            var finish = steps[^1];
            var distToFinish = HaversineMeters(
                position.Longitude, position.Latitude,
                finish.Coordinate[0], finish.Coordinate[1]);
            if (distToFinish <= WaypointArrivalMeters && (!isOffRoute || closestSegIndex >= route.Length - 2))
                isArrived = true;
        }

        var currentStep = steps[targetIndex];
        var nextStep = targetIndex + 1 < steps.Count ? steps[targetIndex + 1] : null;

        var distToNextTurn = isArrived
            ? 0
            : RouteDistanceToIndex(
                position.Longitude, position.Latitude,
                nearestLon, nearestLat,
                closestSegIndex,
                currentStep.RouteCoordinateIndex,
                route,
                isOffRoute,
                currentStep.Coordinate);

        var remaining = isArrived
            ? 0
            : RouteDistanceToIndex(
                position.Longitude, position.Latitude,
                nearestLon, nearestLat,
                closestSegIndex,
                route.Length - 1,
                route,
                isOffRoute,
                route[^1]);

        return new NavigationProgress(
            CurrentStepIndex: targetIndex,
            CurrentStep: currentStep,
            NextStep: nextStep,
            DistanceToNextTurnMeters: distToNextTurn,
            RemainingDistanceMeters: remaining,
            TotalDistanceMeters: totalMeters,
            DistanceFromRouteMeters: distFromRoute,
            IsOffRoute: isOffRoute,
            OffRouteGuidance: offRouteGuidance,
            IsArrived: isArrived);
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

    private static double RouteDistanceToIndex(
        double userLon, double userLat,
        double nearestLon, double nearestLat,
        int closestSegIndex,
        int targetRouteIndex,
        double[][] route,
        bool isOffRoute,
        double[] targetCoord)
    {
        if (isOffRoute || targetRouteIndex <= closestSegIndex)
            return HaversineMeters(userLon, userLat, targetCoord[0], targetCoord[1]);

        double sum = HaversineMeters(nearestLon, nearestLat, route[closestSegIndex + 1][0], route[closestSegIndex + 1][1]);
        for (int i = closestSegIndex + 1; i < targetRouteIndex; i++)
        {
            sum += HaversineMeters(route[i][0], route[i][1], route[i + 1][0], route[i + 1][1]);
        }
        return sum;
    }

    private static (int SegIndex, double DistanceMeters, double NearestLon, double NearestLat)
        FindClosestPointOnRoute(double lon, double lat, double[][] route)
    {
        int bestSeg = 0;
        double bestDist = double.MaxValue;
        double bestLon = route[0][0];
        double bestLat = route[0][1];

        const double metersPerDegLat = 111_320.0;
        var cosLat = Math.Cos(lat * Math.PI / 180.0);
        var metersPerDegLon = metersPerDegLat * Math.Max(0.1, cosLat);

        for (int i = 0; i < route.Length - 1; i++)
        {
            var ax = (route[i][0] - lon) * metersPerDegLon;
            var ay = (route[i][1] - lat) * metersPerDegLat;
            var bx = (route[i + 1][0] - lon) * metersPerDegLon;
            var by = (route[i + 1][1] - lat) * metersPerDegLat;

            var dx = bx - ax;
            var dy = by - ay;
            var lenSq = dx * dx + dy * dy;
            var t = lenSq > 1e-6 ? Math.Clamp(-(ax * dx + ay * dy) / lenSq, 0.0, 1.0) : 0.0;

            var projLon = route[i][0] + t * (route[i + 1][0] - route[i][0]);
            var projLat = route[i][1] + t * (route[i + 1][1] - route[i][1]);
            var d = HaversineMeters(lon, lat, projLon, projLat);

            if (d < bestDist)
            {
                bestDist = d;
                bestSeg = i;
                bestLon = projLon;
                bestLat = projLat;
            }
        }

        return (bestSeg, bestDist, bestLon, bestLat);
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

    private static string CompassDirection(double bearing)
    {
        string[] dirs = ["north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest"];
        var index = (int)Math.Round(((bearing % 360) + 360) % 360 / 45.0) % 8;
        return dirs[index];
    }
}
