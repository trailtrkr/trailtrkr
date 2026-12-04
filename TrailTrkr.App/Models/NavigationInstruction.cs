namespace TrailTrkr.App.Models;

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

public sealed record NavigationProgress(
    int CurrentStepIndex,
    NavigationStep CurrentStep,
    NavigationStep? NextStep,
    double DistanceToNextTurnMeters,
    double RemainingDistanceMeters,
    double TotalDistanceMeters,
    double DistanceFromRouteMeters,
    bool IsOffRoute,
    string? OffRouteGuidance,
    bool IsArrived);
