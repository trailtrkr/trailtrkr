using TrailTrkr.App.Models;

namespace TrailTrkr.App.Services;

public enum LocationTrackingStatus
{
    Idle,
    RequestingPermission,
    Tracking,
    PermissionDenied,
    Unavailable,
    Error
}

public interface ILocationService
{
    event Action? OnLocationChanged;

    GeoPosition? CurrentLocation { get; }
    LocationTrackingStatus Status { get; }
    string? StatusMessage { get; }

    Task<bool> EnsurePermissionAndStartAsync(CancellationToken cancellationToken = default);
    Task<GeoPosition?> RefreshLocationAsync(CancellationToken cancellationToken = default);
    void OpenAppSettings();
    void StopTracking();
}
