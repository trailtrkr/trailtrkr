using TrailTrkr.App.Models;

namespace TrailTrkr.App.Services;

public interface ITrailService
{
    event Action? OnStateChanged;

    // Trails
    Task RefreshAsync(CancellationToken ct = default);
    IReadOnlyList<Trail> GetTrails(string? searchQuery = null, TrailDifficulty? difficulty = null, bool savedOnly = false);
    Trail? GetTrailById(string id);
    Trail? GetTrailByDatabaseId(Guid databaseId);
    void ToggleSaveTrail(string trailId);
    Task ToggleSaveTrailAsync(string trailId, CancellationToken ct = default);

    // Active Hike Recording Session
    TrailActivity? ActiveHike { get; }
    bool IsRecording { get; }
    bool IsPaused { get; }
    void StartHike(string? trailId = null, string? customTrailName = null);
    void PauseHike();
    void ResumeHike();
    TrailActivity? FinishHike(string? notes = null);
    Task<TrailActivity?> FinishHikeAsync(string? notes = null, CancellationToken ct = default);
    void SimulateHikeStep();
    void TickElapsed();
    void AddTrackDistance(double addedMiles, int addedElevationFeet);

    // History & Reports
    IReadOnlyList<TrailActivity> GetActivityHistory();
    IReadOnlyList<TrailReport> GetReportsForTrail(string trailId);
    IReadOnlyList<TrailReport> GetAllReports();
    void SubmitReport(TrailReport report);

    // Preferences Boilerplate
    bool UseMetricUnits { get; set; }
    bool OfflineMapsEnabled { get; set; }
}
