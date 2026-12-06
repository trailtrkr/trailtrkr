using TrailTrkr.App.Models;
using TrailTrkr.Shared.Navigation;

namespace TrailTrkr.App.Services;

public static class TrailNavigator
{
    private const double WaypointArrivalMeters = 22.0;
    private const double OffRouteThresholdMeters = 50.0;

    public static IReadOnlyList<NavigationStep> BuildSteps(string trailName, double[][] coordinates) =>
        TrailRouteBuilder.BuildSteps(trailName, coordinates);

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
            offRouteGuidance = $"Off trail by {FormatShortDistance(distFromRoute, useMetricUnits)} — head {TrailRouteBuilder.CompassDirection(rejoinBearing)} to rejoin";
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

    public static string FormatShortDistance(double meters, bool useMetric) =>
        TrailRouteBuilder.FormatShortDistance(meters, useMetric);

    public static double HaversineMeters(double lon1, double lat1, double lon2, double lat2) =>
        TrailRouteBuilder.HaversineMeters(lon1, lat1, lon2, lat2);

    public static double BearingDegrees(double lon1, double lat1, double lon2, double lat2) =>
        TrailRouteBuilder.BearingDegrees(lon1, lat1, lon2, lat2);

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
}
