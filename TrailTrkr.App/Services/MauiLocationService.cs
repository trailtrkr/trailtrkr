using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;
using TrailTrkr.App.Models;

namespace TrailTrkr.App.Services;

public sealed class MauiLocationService : ILocationService, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private CancellationTokenSource? _pollCts;
    private bool _listening;
    private bool _disposed;

    public event Action? OnLocationChanged;

    public GeoPosition? CurrentLocation { get; private set; }
    public LocationTrackingStatus Status { get; private set; } = LocationTrackingStatus.Idle;
    public string? StatusMessage { get; private set; }

    public async Task<bool> EnsurePermissionAndStartAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed) return false;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_listening) return true;

            Status = LocationTrackingStatus.RequestingPermission;
            StatusMessage = "Checking location permission…";
            NotifyChanged();

            var permission = await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var current = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (current != PermissionStatus.Granted && current != PermissionStatus.Limited)
                {
                    current = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                }
                return current;
            });

            if (permission != PermissionStatus.Granted && permission != PermissionStatus.Limited)
            {
                Status = LocationTrackingStatus.PermissionDenied;
                StatusMessage = "Location access was denied. Enable Location in iOS Settings (Settings → TrailTrkr → Location).";
                NotifyChanged();
                return false;
            }

            // Grab an immediate fix if available while continuous updates warm up.
            await TryFetchInitialFixAsync(cancellationToken);

            var started = await StartContinuousUpdatesAsync();
            if (started)
            {
                Status = LocationTrackingStatus.Tracking;
                StatusMessage = null;
                NotifyChanged();
            }

            return started;
        }
        catch (FeatureNotSupportedException)
        {
            Status = LocationTrackingStatus.Unavailable;
            StatusMessage = "Location services are not supported on this device.";
            NotifyChanged();
            return false;
        }
        catch (FeatureNotEnabledException)
        {
            Status = LocationTrackingStatus.Unavailable;
            StatusMessage = "Location services are turned off. Enable GPS / Location Services on this device.";
            NotifyChanged();
            return false;
        }
        catch (PermissionException ex)
        {
            Status = LocationTrackingStatus.PermissionDenied;
            StatusMessage = $"Location permission required ({ex.Message}). Enable Location in Settings → TrailTrkr, or do a Clean & Rebuild so Info.plist updates.";
            NotifyChanged();
            return false;
        }
        catch (Exception ex)
        {
            Status = LocationTrackingStatus.Error;
            StatusMessage = $"Unable to start location tracking: {ex.Message}";
            NotifyChanged();
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<GeoPosition?> RefreshLocationAsync(CancellationToken cancellationToken = default)
    {
        if (!await EnsurePermissionAndStartAsync(cancellationToken))
            return null;

        try
        {
            var location = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(8)),
                cancellationToken);

            if (location is not null)
                UpdateCurrentLocation(location);
        }
        catch (FeatureNotEnabledException)
        {
            Status = LocationTrackingStatus.Unavailable;
            StatusMessage = "Location services are turned off on this device.";
            NotifyChanged();
        }
        catch (OperationCanceledException) { }
        catch
        {
            // Keep existing location stream alive if a single one-shot refresh fails.
        }

        return CurrentLocation;
    }

    public void OpenAppSettings()
    {
        MainThread.BeginInvokeOnMainThread(() => AppInfo.Current.ShowSettingsUI());
    }

    public void StopTracking()
    {
        _pollCts?.Cancel();
        _pollCts?.Dispose();
        _pollCts = null;

        if (_listening)
        {
            Geolocation.Default.LocationChanged -= HandleLocationChanged;
            try
            {
                if (Geolocation.Default.IsListeningForeground)
                    Geolocation.Default.StopListeningForeground();
            }
            catch { }
            _listening = false;
        }

        if (Status == LocationTrackingStatus.Tracking)
        {
            Status = LocationTrackingStatus.Idle;
            NotifyChanged();
        }
    }

    private async Task TryFetchInitialFixAsync(CancellationToken cancellationToken)
    {
        try
        {
            var lastKnown = await MainThread.InvokeOnMainThreadAsync(() =>
                Geolocation.Default.GetLastKnownLocationAsync());
            if (lastKnown is not null)
                UpdateCurrentLocation(lastKnown);

            using var quickCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            quickCts.CancelAfter(TimeSpan.FromSeconds(4));
            var fresh = await MainThread.InvokeOnMainThreadAsync(() =>
                Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(4)),
                    quickCts.Token));
            if (fresh is not null)
                UpdateCurrentLocation(fresh);
        }
        catch
        {
            // Continuous tracking will deliver fixes once GPS locks.
        }
    }

    private async Task<bool> StartContinuousUpdatesAsync()
    {
        try
        {
            Geolocation.Default.LocationChanged -= HandleLocationChanged;
            Geolocation.Default.LocationChanged += HandleLocationChanged;

            if (!Geolocation.Default.IsListeningForeground)
            {
                var request = new GeolocationListeningRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(2));
                var ok = await MainThread.InvokeOnMainThreadAsync(() =>
                    Geolocation.Default.StartListeningForegroundAsync(request));

                if (!ok)
                {
                    Geolocation.Default.LocationChanged -= HandleLocationChanged;
                    StartPollingFallback();
                    _listening = true;
                    return true;
                }
            }

            _listening = true;
            return true;
        }
        catch (FeatureNotSupportedException)
        {
            Geolocation.Default.LocationChanged -= HandleLocationChanged;
            StartPollingFallback();
            _listening = true;
            return true;
        }
    }

    private void StartPollingFallback()
    {
        _pollCts?.Cancel();
        _pollCts?.Dispose();
        _pollCts = new CancellationTokenSource();
        var token = _pollCts.Token;

        _ = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
            while (!token.IsCancellationRequested && await timer.WaitForNextTickAsync(token))
            {
                try
                {
                    var loc = await MainThread.InvokeOnMainThreadAsync(() =>
                        Geolocation.Default.GetLocationAsync(
                            new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(4)),
                            token));
                    if (loc is not null)
                        UpdateCurrentLocation(loc);
                }
                catch (OperationCanceledException) { break; }
                catch { }
            }
        }, token);
    }

    private void HandleLocationChanged(object? sender, GeolocationLocationChangedEventArgs e)
    {
        UpdateCurrentLocation(e.Location);
    }

    private void UpdateCurrentLocation(Location location)
    {
        CurrentLocation = new GeoPosition(
            location.Latitude,
            location.Longitude,
            location.Altitude,
            location.Course,
            location.Accuracy,
            location.Timestamp);
        Status = LocationTrackingStatus.Tracking;
        StatusMessage = null;
        NotifyChanged();
    }

    private void NotifyChanged() => OnLocationChanged?.Invoke();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopTracking();
        _gate.Dispose();
    }
}
