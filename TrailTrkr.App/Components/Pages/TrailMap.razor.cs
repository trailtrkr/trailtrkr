using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TrailTrkr.App.DTOs;
using TrailTrkr.App.Models;
using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Components.Pages;

public partial class TrailMap
{
    [SupplyParameterFromQuery(Name = "trailhead")] public string? TrailheadId { get; set; }
    [SupplyParameterFromQuery(Name = "custom")] public Guid? CustomId { get; set; }

    private ElementReference _canvas;
    private IJSObjectReference? _module, _map;
    private DotNetObjectReference<TrailMap>? _self;
    private readonly List<double[]> _points = [];
    private List<CustomTrail> _trails = [];
    private List<object> _mapReports = [];
    private int _reportCount;
    private string _name = "";
    private string? _mapError, _notice;
    private Guid? _lastSavedCustomId;
    private bool _ready, _drawing, _saving, _disposed, _focusRequested, _hasCenteredOnUser, _shareTrail;

    protected override void OnInitialized()
    {
        Catalog.OnStateChanged += HandleCatalogOrReportChanged;
        ReportRepo.OnReportsChanged += HandleReportsChanged;
    }

    protected override void OnParametersSet() => _focusRequested = true;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadMapAsync();
            if (!_disposed) StateHasChanged();
        }
        else if (_ready && _focusRequested)
        {
            await FocusRequestedTrailAsync();
        }
    }

    private async Task LoadMapAsync()
    {
        _mapError = null;
        _notice = null;
        if (Catalog.GetTrails().Count == 0)
            await Catalog.RefreshAsync();

        try
        {
            _trails = (await CustomTrails.ListAsync()).ToList();
        }
        catch (Exception ex)
        {
            _notice = $"Could not load custom trails from TrailTrkr.Api: {ex.Message}";
        }

        _mapReports = await LoadMapReportsAsync();
        _reportCount = _mapReports.Count;

        try
        {
            if (_disposed) return;
            await ReleaseMapAsync();
            _module ??= await JS.InvokeAsync<IJSObjectReference>("import", "./trail-map.js");
            if (_disposed) { await _module.DisposeAsync(); return; }
            _self ??= DotNetObjectReference.Create(this);
            _map = await _module.InvokeAsync<IJSObjectReference>("createMap", _canvas, _self);
            if (_disposed) { await ReleaseMapAsync(); return; }

            var trailheads = Catalog.GetTrails().Select(t => new { t.Id, t.Name, t.Longitude, t.Latitude, t.RouteCoordinates });
            _mapError = await _map.InvokeAsync<string?>("start", trailheads, _trails, Catalog.UseMetricUnits, _mapReports);
            if (_disposed) return;
            _ready = _mapError is null;
            if (_ready)
            {
                await FocusRequestedTrailAsync();
                LocationService.OnLocationChanged -= HandleLocationChanged;
                LocationService.OnLocationChanged += HandleLocationChanged;
                _ = StartLocationTrackingAsync();
            }
            else await ReleaseMapAsync();
        }
        catch (Exception e) when (_disposed && e is JSException or ObjectDisposedException)
        {
            // Navigating away can interrupt an outstanding module or map initialization.
        }
        catch (JSException)
        {
            _ready = false;
            _mapError = "The map could not start. Retry to reload it.";
        }
    }

    private async Task<List<object>> LoadMapReportsAsync()
    {
        var reports = new List<ReportDto>();
        try
        {
            if (AuthService.IsAuthenticated)
            {
                reports.AddRange(await ReportRepo.GetAllVisibleReportsAsync());
            }
            else
            {
                var tasks = Catalog.GetTrails()
                    .Take(15)
                    .Select(t => ReportRepo.GetReportsForTrailAsync(t.DatabaseId));
                var batches = await Task.WhenAll(tasks);
                foreach (var batch in batches)
                    reports.AddRange(batch);
            }
        }
        catch
        {
            // Keep the trail map responsive even if reports fail to load.
        }

        return reports
            .DistinctBy(r => r.Id)
            .OrderByDescending(r => r.SubmittedAt)
            .Select(CreateMapReportPayload)
            .ToList();
    }

    private object CreateMapReportPayload(ReportDto r)
    {
        var isCondition = r.ReportTypeCode == ReportTypeCodes.TrailCondition;
        var title = isCondition
            ? (r.TrailConditionReport?.ConditionType?.Name ?? "Trail Condition")
            : (r.WildlifeObservation?.Species?.CommonName
                ?? r.WildlifeObservation?.TentativeSpeciesName
                ?? "Wildlife / Flora Sighting");
        var summary = isCondition
            ? r.TrailConditionReport?.Description
            : r.WildlifeObservation?.Notes;
        var trimmedSummary = string.IsNullOrWhiteSpace(summary)
            ? string.Empty
            : (summary.Length > 120 ? summary[..117].TrimEnd() + "…" : summary);
        var color = isCondition || r.WildlifeObservation?.IsInvasive == true
            ? "#dc2626"
            : "#d97706";

        string? detailUrl = null;
        if (r.TrailId is Guid tid)
        {
            if (Catalog.GetTrailByDatabaseId(tid) is { } official)
                detailUrl = $"trail/{Uri.EscapeDataString(official.Id)}";
            else if (_trails.Any(c => c.Id == tid))
                detailUrl = $"custom-trail/{tid:D}";
        }

        return new
        {
            r.Id,
            r.Location.Longitude,
            r.Location.Latitude,
            Title = title,
            Category = isCondition ? "Trail Condition" : "Wildlife & Flora",
            Status = r.ReportStatusCode,
            Summary = trimmedSummary,
            Submitted = r.SubmittedAt.ToLocalTime().ToString("MMM d, h:mm tt"),
            Color = color,
            DetailUrl = detailUrl
        };
    }

    private async Task FocusRequestedTrailAsync()
    {
        _focusRequested = false;
        if (CustomId is Guid id && _trails.FirstOrDefault(t => t.Id == id) is { } route)
            await _map!.InvokeVoidAsync("focusTrail", (object)route.Geometry.Coordinates);
        else if (TrailheadId is not null && Catalog.GetTrailById(TrailheadId) is { } head)
        {
            double[][] coords = head.RouteCoordinates.Length >= 2
                ? head.RouteCoordinates
                : [[head.Longitude, head.Latitude]];
            await _map!.InvokeVoidAsync("focusTrail", (object)coords);
        }
    }

    private string FormatDistance(double miles) => Catalog.UseMetricUnits
        ? $"{miles * 1.609344:0.00} km" : $"{miles:0.00} mi";

    private async Task BeginDrawingAsync()
    {
        if (!AuthService.IsAuthenticated)
        {
            _notice = "Sign in as a TrailUser to draw and save custom trails.";
            return;
        }
        _notice = null;
        _lastSavedCustomId = null;
        _shareTrail = false;
        _drawing = true;
        await _map!.InvokeVoidAsync("setDrawing", true);
    }

    private void OpenSignIn()
    {
        Navigation.NavigateTo("/");
        AuthService.ExitGuestMode();
    }

    [JSInvokable]
    public async Task AddWaypoint(double longitude, double latitude)
    {
        if (!_drawing || _saving || _disposed || !double.IsFinite(longitude) || !double.IsFinite(latitude)
            || longitude is < -180 or > 180 || latitude is < -90 or > 90) return;
        if (_points.Count > 0 && _points[^1][0] == longitude && _points[^1][1] == latitude) return;
        _points.Add([longitude, latitude]);
        await UpdateDraftAsync();
        if (!_disposed) StateHasChanged();
    }

    private async Task UndoAsync()
    {
        if (_points.Count == 0 || _saving) return;
        _points.RemoveAt(_points.Count - 1);
        await UpdateDraftAsync();
    }

    private ValueTask UpdateDraftAsync() => _map!.InvokeVoidAsync("setDraft", _points);

    private async Task CancelDrawingAsync()
    {
        _drawing = false;
        _points.Clear();
        _name = "";
        _shareTrail = false;
        _notice = null;
        await _map!.InvokeVoidAsync("setDrawing", false);
    }

    private async Task SaveAsync()
    {
        if (_saving || !_drawing) return;
        if (!AuthService.IsAuthenticated)
        {
            _notice = "Please sign in as a TrailUser to save custom trails.";
            return;
        }
        _saving = true;
        try
        {
            var trail = await CustomTrails.CreateAsync(new CreateCustomTrailDto(_name, _points.ToArray(), _shareTrail));
            if (_disposed) return;
            _trails.Add(trail);
            await CancelDrawingAsync();
            if (_disposed) return;
            await _map!.InvokeVoidAsync("setSaved", _trails);
            _lastSavedCustomId = trail.Id;
            _notice = $"Saved {trail.Properties.Name} ({(trail.Properties.IsShared ? "Shared Custom" : "Personal")}).";
        }
        catch (TrailApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            _notice = "Please sign in as a TrailUser to save custom trails.";
        }
        catch (ArgumentException e)
        {
            _notice = e.Message;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            _notice = "Could not save to this device. Your drawing is still here. Retry when storage is available.";
        }
        catch (JSException)
        {
            // Map updates happen only after the GeoJSON commit.
            _notice = "Trail saved to this device.";
            _ready = false;
            _mapError = "Reload the map to display your saved trail.";
        }
        finally
        {
            _saving = false;
        }
    }

    private async ValueTask ReleaseMapAsync()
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

    private async Task StartLocationTrackingAsync()
    {
        if (_disposed || !_ready) return;
        if (LocationService.CurrentLocation is { } initial)
            await UpdateUserMarkerAsync(initial, centerIfFirst: CustomId is null && TrailheadId is null);

        await LocationService.EnsurePermissionAndStartAsync();
        if (!_disposed && LocationService.CurrentLocation is { } latest)
            await UpdateUserMarkerAsync(latest, centerIfFirst: CustomId is null && TrailheadId is null);
    }

    private void HandleLocationChanged()
    {
        if (_disposed || !_ready || LocationService.CurrentLocation is not { } pos) return;
        _ = InvokeAsync(() => UpdateUserMarkerAsync(pos, centerIfFirst: CustomId is null && TrailheadId is null));
    }

    private void HandleCatalogOrReportChanged()
    {
        if (!_disposed) _ = InvokeAsync(StateHasChanged);
    }

    private void HandleReportsChanged()
    {
        if (_disposed) return;
        _ = InvokeAsync(async () =>
        {
            _mapReports = await LoadMapReportsAsync();
            _reportCount = _mapReports.Count;
            if (!_disposed && _ready && _map is not null)
            {
                try { await _map.InvokeVoidAsync("setReports", _mapReports); }
                catch (JSException) { }
                catch (JSDisconnectedException) { }
            }
            if (!_disposed) StateHasChanged();
        });
    }

    private async Task UpdateUserMarkerAsync(GeoPosition pos, bool centerIfFirst)
    {
        if (_disposed || !_ready || _map is null) return;
        var shouldCenter = centerIfFirst && !_hasCenteredOnUser && !_drawing;
        if (shouldCenter) _hasCenteredOnUser = true;
        try
        {
            await _map.InvokeVoidAsync("setUserLocation", pos.Longitude, pos.Latitude, shouldCenter);
        }
        catch (JSException) { }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
    }

    private async Task LocateMeAsync()
    {
        _notice = null;
        var pos = await LocationService.RefreshLocationAsync();
        if (_disposed || !_ready || _map is null) return;

        if (pos is null)
        {
            _notice = LocationService.StatusMessage ?? "Could not determine your current location.";
            return;
        }

        _hasCenteredOnUser = true;
        await _map.InvokeVoidAsync("setUserLocation", pos.Longitude, pos.Latitude, true);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        Catalog.OnStateChanged -= HandleCatalogOrReportChanged;
        ReportRepo.OnReportsChanged -= HandleReportsChanged;
        LocationService.OnLocationChanged -= HandleLocationChanged;
        await ReleaseMapAsync();
        _self?.Dispose();
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
    }
}
