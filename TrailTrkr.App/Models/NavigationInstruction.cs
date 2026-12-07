using TrailTrkr.Shared.Navigation;

namespace TrailTrkr.App.Models;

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
