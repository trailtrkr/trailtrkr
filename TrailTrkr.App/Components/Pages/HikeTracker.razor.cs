using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TrailTrkr.App.DTOs;
using TrailTrkr.App.Models;
using TrailTrkr.App.Services;
using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Navigation;

namespace TrailTrkr.App.Components.Pages;

public partial class HikeTracker
{
    private const double MinTrackDeltaMeters = 3.0;
    private const double MaxTrackJumpMeters = 200.0;
    private const double SimulatedStepMeters = 18.0;

    [SupplyParameterFromQuery(Name = "trailId")]
    public string? QueryTrailId { get; set; }

    [SupplyParameterFromQuery(Name = "custom")]
    public Guid? QueryCustomId { get; set; }

    private ElementReference _mapCanvas;
    private IJSObjectReference? _module, _map;

    private IReadOnlyList<Trail> _allTrails = [];
    private IReadOnlyList<CustomTrail> _customTrails = [];
    private string _selectedTrailKey = string.Empty;
    private double[][] _activeRoute = [];
    private IReadOnlyList<NavigationStep> _steps = [];
    private NavigationProgress? _progress;
    private int _currentStepIndex;

    private readonly List<double[]> _recordedBreadcrumbs = [];
    private double[][] _lastFinishedBreadcrumbs = [];
    private bool _canSaveRecordedRoute;
    private GeoPosition? _lastRecordedPosition;
    private GeoPosition? _simulatedPosition;
    private int _simSegmentIndex;
    private double _simSegmentProgress;
    private bool _simulatingWalk;

    private string _hikeNotes = string.Empty;
    private TrailActivity? _lastSavedHike;
    private Timer? _tickTimer;

    private bool _mapReady, _disposed, _followUser = true, _showAllSteps;
    private string? _mapError;
    private string? _saveError;

    private GeoPosition? ActiveDisplayPosition =>
        _simulatingWalk && _simulatedPosition is not null
            ? _simulatedPosition
            : LocationService.CurrentLocation;

    protected override async Task OnInitializedAsync()
    {
        if (!AuthService.IsAuthenticated) return;

        if (TrailService.GetTrails().Count == 0)
            await TrailService.RefreshAsync();

        _allTrails = TrailService.GetTrails();
        try
        {
            _customTrails = await CustomTrails.ListAsync();
        }
        catch
        {
            _customTrails = [];
        }

        TrailService.OnStateChanged += HandleStateChanged;
        LocationService.OnLocationChanged += HandleLocationChanged;

        if (TrailService.IsRecording && TrailService.ActiveHike?.TrailId is { } activeId)
        {
            _selectedTrailKey = activeId.StartsWith("custom:", StringComparison.OrdinalIgnoreCase)
                ? activeId
                : $"catalog:{activeId}";
            ApplySelectedRoute(resetProgress: false);
        }

        _tickTimer = new Timer(_ =>
        {
            if (_disposed) return;
            if (TrailService.IsRecording && !TrailService.IsPaused)
            {
                _ = InvokeAsync(HandleRecordingTickAsync);
            }
        }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    protected override async Task OnParametersSetAsync()
    {
        if (!AuthService.IsAuthenticated || TrailService.IsRecording) return;

        if (QueryCustomId is Guid customId)
        {
            var key = $"custom:{customId}";
            if (_selectedTrailKey != key)
            {
                _selectedTrailKey = key;
                ApplySelectedRoute(resetProgress: true);
                await SyncMiniMapRouteAsync(focusRoute: true);
            }
        }
        else if (!string.IsNullOrWhiteSpace(QueryTrailId))
        {
            var key = $"catalog:{QueryTrailId}";
            if (_selectedTrailKey != key)
            {
                _selectedTrailKey = key;
                ApplySelectedRoute(resetProgress: true);
                await SyncMiniMapRouteAsync(focusRoute: true);
            }
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || !AuthService.IsAuthenticated) return;

        await LoadMiniMapAsync();
        await RequestLocationAsync();
        if (!_disposed) StateHasChanged();
    }

    private void OpenFieldCapture()
    {
        if (_selectedTrailKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
        {
            var customId = _selectedTrailKey["custom:".Length..];
            Navigation.NavigateTo($"/record?custom={Uri.EscapeDataString(customId)}");
        }
        else if (_selectedTrailKey.StartsWith("catalog:", StringComparison.OrdinalIgnoreCase))
        {
            var slug = _selectedTrailKey["catalog:".Length..];
            Navigation.NavigateTo($"/record?trailId={Uri.EscapeDataString(slug)}");
        }
        else
        {
            Navigation.NavigateTo("/record");
        }
    }

    private async Task LoadMiniMapAsync()
    {
        _mapError = null;
        try
        {
            if (_disposed) return;
            await ReleaseMiniMapAsync();

            _module ??= await JS.InvokeAsync<IJSObjectReference>("import", "./trail-map.js");
            if (_disposed) return;

            _map = await _module.InvokeAsync<IJSObjectReference>("createMap", _mapCanvas, null);
            if (_disposed) { await ReleaseMiniMapAsync(); return; }

            var trailheads = _allTrails.Select(t => new { t.Id, t.Name, t.Longitude, t.Latitude, t.RouteCoordinates });
            _mapError = await _map.InvokeAsync<string?>("start", trailheads, _customTrails, TrailService.UseMetricUnits);
            if (_disposed) return;

            _mapReady = _mapError is null;
            if (_mapReady)
            {
                await SyncMiniMapRouteAsync(focusRoute: _activeRoute.Length >= 2);
                if (ActiveDisplayPosition is { } pos)
                    await PushLocationToMapAsync(pos, center: _activeRoute.Length < 2);
            }
            else
            {
                await ReleaseMiniMapAsync();
            }
        }
        catch (Exception e) when (_disposed && e is JSException or ObjectDisposedException) { }
        catch (JSException)
        {
            _mapReady = false;
            _mapError = "Could not load live map.";
        }
    }

    private async Task OnTrailSelectionChangedAsync(ChangeEventArgs e)
    {
        _selectedTrailKey = e.Value?.ToString() ?? string.Empty;
        ApplySelectedRoute(resetProgress: true);
        await SyncMiniMapRouteAsync(focusRoute: _activeRoute.Length >= 2);
    }

    private void ApplySelectedRoute(bool resetProgress)
    {
        if (resetProgress)
        {
            _currentStepIndex = 0;
            _progress = null;
        }

        if (string.IsNullOrWhiteSpace(_selectedTrailKey))
        {
            _activeRoute = [];
            _steps = [];
            _progress = null;
            return;
        }

        if (_selectedTrailKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase)
            && Guid.TryParse(_selectedTrailKey["custom:".Length..], out var customId)
            && _customTrails.FirstOrDefault(t => t.Id == customId) is { } customTrail)
        {
            _activeRoute = customTrail.Geometry.Coordinates;
            _steps = TrailNavigator.BuildSteps(customTrail.Properties.Name, _activeRoute);
        }
        else if (_selectedTrailKey.StartsWith("catalog:", StringComparison.OrdinalIgnoreCase)
                 && _allTrails.FirstOrDefault(t => string.Equals(t.Id, _selectedTrailKey["catalog:".Length..], StringComparison.OrdinalIgnoreCase)) is { } catalogTrail)
        {
            _activeRoute = catalogTrail.RouteCoordinates;
            _steps = TrailNavigator.BuildSteps(catalogTrail.Name, _activeRoute);
        }
        else
        {
            _activeRoute = [];
            _steps = [];
        }

        if (ActiveDisplayPosition is { } pos && _steps.Count > 0)
            EvaluateNavigation(pos);
    }

    private async Task RequestLocationAsync()
    {
        await LocationService.EnsurePermissionAndStartAsync();
        if (_disposed) return;

        if (ActiveDisplayPosition is { } pos)
        {
            if (_steps.Count > 0)
                EvaluateNavigation(pos);

            await PushLocationToMapAsync(pos, center: _activeRoute.Length < 2 || _followUser);
        }
    }

    private async Task RecenterOnUserAsync()
    {
        _followUser = true;
        var pos = ActiveDisplayPosition ?? await LocationService.RefreshLocationAsync();
        if (_disposed || pos is null || !_mapReady || _map is null) return;

        try
        {
            await _map.InvokeVoidAsync("centerOn", pos.Longitude, pos.Latitude, 16);
        }
        catch (JSException) { }
    }

    private async Task StartRecordingAsync()
    {
        _lastSavedHike = null;
        _simulatingWalk = false;
        _simulatedPosition = null;
        _simSegmentIndex = 0;
        _simSegmentProgress = 0;
        _currentStepIndex = 0;
        _recordedBreadcrumbs.Clear();
        _lastRecordedPosition = LocationService.CurrentLocation;

        if (_lastRecordedPosition is { } startPos)
            _recordedBreadcrumbs.Add([startPos.Longitude, startPos.Latitude]);

        if (_selectedTrailKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase)
            && Guid.TryParse(_selectedTrailKey["custom:".Length..], out var customId)
            && _customTrails.FirstOrDefault(t => t.Id == customId) is { } customTrail)
        {
            TrailService.StartHike(_selectedTrailKey, customTrail.Properties.Name);
        }
        else if (_selectedTrailKey.StartsWith("catalog:", StringComparison.OrdinalIgnoreCase))
        {
            TrailService.StartHike(_selectedTrailKey["catalog:".Length..]);
        }
        else
        {
            TrailService.StartHike();
        }

        await RequestLocationAsync();
        await SyncMiniMapRouteAsync(focusRoute: false);
    }

    private void PauseRecording() => TrailService.PauseHike();
    private void ResumeRecording() => TrailService.ResumeHike();

    private async Task FinishAndSaveAsync()
    {
        _saveError = null;
        try
        {
            _simulatingWalk = false;
            _simulatedPosition = null;
            _lastFinishedBreadcrumbs = _recordedBreadcrumbs.Select(p => (double[])p.Clone()).ToArray();
            _canSaveRecordedRoute = TrailLineString.IsValidPath(_lastFinishedBreadcrumbs);
            _lastSavedHike = await TrailService.FinishHikeAsync(_hikeNotes);
            _hikeNotes = string.Empty;
            _recordedBreadcrumbs.Clear();
            _lastRecordedPosition = null;

            if (_mapReady && _map is not null)
            {
                try
                {
                    await _map.InvokeVoidAsync("setRecordedTrack", Array.Empty<double[]>());
                }
                catch (JSException) { }
            }
        }
        catch (TrailApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            _saveError = "Please sign in as a TrailUser on the Profile tab to save hikes.";
        }
        catch (Exception ex)
        {
            _saveError = $"Could not save hike: {ex.Message}";
        }
    }

    private async Task SaveRecordedAsCustomTrailAsync()
    {
        if (!_canSaveRecordedRoute || _lastSavedHike is null) return;
        _saveError = null;

        try
        {
            var defaultName = $"Custom Hike ({_lastSavedHike.StartTime:MMM d, h:mm tt})";
            var created = await CustomTrails.CreateAsync(new CreateCustomTrailDto(
                Name: defaultName,
                Coordinates: _lastFinishedBreadcrumbs,
                IsShared: false,
                Description: string.IsNullOrWhiteSpace(_lastSavedHike.Notes) ? null : _lastSavedHike.Notes));

            _canSaveRecordedRoute = false;
            Navigation.NavigateTo($"/custom-trail/{created.Id}");
        }
        catch (TrailApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            _saveError = "Please sign in as a TrailUser on the Profile tab to save custom trails.";
        }
        catch (Exception ex)
        {
            _saveError = $"Could not save custom trail: {ex.Message}";
        }
    }

    private void ToggleWalkSimulation()
    {
        if (_activeRoute.Length < 2) return;

        _simulatingWalk = !_simulatingWalk;
        if (_simulatingWalk)
        {
            _simSegmentIndex = 0;
            _simSegmentProgress = 0;
            _currentStepIndex = 0;
            _recordedBreadcrumbs.Clear();
            var start = _activeRoute[0];
            _simulatedPosition = new GeoPosition(start[1], start[0], 200, null, 5, DateTimeOffset.UtcNow);
            _recordedBreadcrumbs.Add([start[0], start[1]]);
            EvaluateNavigation(_simulatedPosition);
            _ = PushLocationToMapAsync(_simulatedPosition, center: true);
            _ = SyncMiniMapRouteAsync(focusRoute: false);
        }
        else
        {
            _simulatedPosition = null;
            if (LocationService.CurrentLocation is { } realPos)
            {
                EvaluateNavigation(realPos);
                _ = PushLocationToMapAsync(realPos, center: true);
            }
        }
    }

    private async Task HandleRecordingTickAsync()
    {
        if (_disposed || !TrailService.IsRecording || TrailService.IsPaused) return;

        if (_simulatingWalk && _activeRoute.Length >= 2)
        {
            AdvanceSimulatedWalk();
            TrailService.TickElapsed();
            if (_simulatedPosition is { } sim)
            {
                EvaluateNavigation(sim);
                await PushLocationToMapAsync(sim, center: _followUser);
                await SyncMiniMapRouteAsync(focusRoute: false);
            }
        }
        else
        {
            TrailService.TickElapsed();
        }
    }

    private void AdvanceSimulatedWalk()
    {
        if (_simSegmentIndex >= _activeRoute.Length - 1) return;

        var start = _activeRoute[_simSegmentIndex];
        var end = _activeRoute[_simSegmentIndex + 1];
        var segMeters = Math.Max(1.0, TrailNavigator.HaversineMeters(start[0], start[1], end[0], end[1]));

        _simSegmentProgress += SimulatedStepMeters / segMeters;
        while (_simSegmentProgress >= 1.0 && _simSegmentIndex < _activeRoute.Length - 1)
        {
            _simSegmentProgress -= 1.0;
            _simSegmentIndex++;
            if (_simSegmentIndex < _activeRoute.Length - 1)
            {
                start = _activeRoute[_simSegmentIndex];
                end = _activeRoute[_simSegmentIndex + 1];
                segMeters = Math.Max(1.0, TrailNavigator.HaversineMeters(start[0], start[1], end[0], end[1]));
            }
        }

        double lon, lat;
        if (_simSegmentIndex >= _activeRoute.Length - 1)
        {
            lon = _activeRoute[^1][0];
            lat = _activeRoute[^1][1];
        }
        else
        {
            var t = Math.Clamp(_simSegmentProgress, 0.0, 1.0);
            lon = start[0] + t * (end[0] - start[0]);
            lat = start[1] + t * (end[1] - start[1]);
        }

        var prev = _simulatedPosition;
        _simulatedPosition = new GeoPosition(lat, lon, 205, null, 4, DateTimeOffset.UtcNow);
        _recordedBreadcrumbs.Add([lon, lat]);

        if (prev is not null)
        {
            var deltaMiles = TrailNavigator.HaversineMeters(prev.Longitude, prev.Latitude, lon, lat) / 1609.344;
            var elevStep = _recordedBreadcrumbs.Count % 4 == 0 ? 2 : 0;
            TrailService.AddTrackDistance(deltaMiles, elevStep);
        }
    }

    private void HandleLocationChanged()
    {
        if (_disposed || _simulatingWalk || LocationService.CurrentLocation is not { } pos) return;

        _ = InvokeAsync(async () =>
        {
            if (_disposed) return;

            if (TrailService.IsRecording && !TrailService.IsPaused)
            {
                if (_lastRecordedPosition is { } prev)
                {
                    var deltaMeters = TrailNavigator.HaversineMeters(
                        prev.Longitude, prev.Latitude,
                        pos.Longitude, pos.Latitude);

                    if (deltaMeters is >= MinTrackDeltaMeters and <= MaxTrackJumpMeters)
                    {
                        var elevDeltaFeet = 0;
                        if (pos.AltitudeMeters.HasValue && prev.AltitudeMeters.HasValue)
                        {
                            var diffMeters = pos.AltitudeMeters.Value - prev.AltitudeMeters.Value;
                            if (diffMeters > 0.5)
                                elevDeltaFeet = (int)Math.Round(diffMeters * 3.28084);
                        }

                        TrailService.AddTrackDistance(deltaMeters / 1609.344, elevDeltaFeet);
                        _recordedBreadcrumbs.Add([pos.Longitude, pos.Latitude]);
                        _lastRecordedPosition = pos;
                    }
                }
                else
                {
                    _lastRecordedPosition = pos;
                    _recordedBreadcrumbs.Add([pos.Longitude, pos.Latitude]);
                }
            }

            if (_steps.Count > 0)
                EvaluateNavigation(pos);

            await PushLocationToMapAsync(pos, center: _followUser);
            await SyncMiniMapRouteAsync(focusRoute: false);
            StateHasChanged();
        });
    }

    private void EvaluateNavigation(GeoPosition pos)
    {
        _progress = TrailNavigator.EvaluateProgress(
            pos, _steps, _activeRoute, _currentStepIndex, TrailService.UseMetricUnits);
        if (_progress is not null)
            _currentStepIndex = _progress.CurrentStepIndex;
    }

    private async Task PushLocationToMapAsync(GeoPosition pos, bool center)
    {
        if (_disposed || !_mapReady || _map is null) return;
        try
        {
            await _map.InvokeVoidAsync("setUserLocation", pos.Longitude, pos.Latitude, center);
            if (_recordedBreadcrumbs.Count >= 2)
                await _map.InvokeVoidAsync("setRecordedTrack", _recordedBreadcrumbs);
        }
        catch (JSException) { }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
    }

    private async Task SyncMiniMapRouteAsync(bool focusRoute)
    {
        if (_disposed || !_mapReady || _map is null) return;
        try
        {
            var nextCoord = _progress?.CurrentStep.Coordinate
                ?? (_steps.Count > 1 ? _steps[1].Coordinate : _activeRoute.FirstOrDefault());

            await _map.InvokeVoidAsync("setNavigationRoute", _activeRoute, nextCoord);
            if (focusRoute && _activeRoute.Length >= 2)
                await _map.InvokeVoidAsync("focusTrail", (object)_activeRoute);
        }
        catch (JSException) { }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
    }

    private string FormatDistance(double miles) => TrailService.UseMetricUnits
        ? $"{miles * 1.609344:0.00} km" : $"{miles:0.00} mi";

    private string FormatMetricDistance(double miles) => TrailService.UseMetricUnits
        ? $"{miles * 1.609344:0.00}" : $"{miles:0.00}";

    private string FormatElevation(int feet) => TrailService.UseMetricUnits
        ? $"{(int)Math.Round(feet * 0.3048)}" : $"{feet}";

    private static string FormatCoords(double lat, double lon)
    {
        var ns = lat >= 0 ? "N" : "S";
        var ew = lon >= 0 ? "E" : "W";
        return $"{Math.Abs(lat):0.0000}° {ns}, {Math.Abs(lon):0.0000}° {ew}";
    }

    private void HandleStateChanged()
    {
        if (!_disposed) _ = InvokeAsync(StateHasChanged);
    }

    private async ValueTask ReleaseMiniMapAsync()
    {
        var map = _map;
        _map = null;
        if (map is null) return;
        try
        {
            await map.InvokeVoidAsync("dispose");
            await map.DisposeAsync();
        }
        catch (JSDisconnectedException) { }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        TrailService.OnStateChanged -= HandleStateChanged;
        LocationService.OnLocationChanged -= HandleLocationChanged;
        _tickTimer?.Dispose();
        await ReleaseMiniMapAsync();
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
    }
}
