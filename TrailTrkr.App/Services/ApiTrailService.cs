using System.Text.Json;
using TrailTrkr.App.Models;
using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Services;

/// <summary>
/// API-backed implementation of <see cref="ITrailService"/> communicating with Postgres-backed TrailTrkr.Api,
/// storing device-level bookmarks and personal hike activity logs in user Preferences (no local SQLite DB).
/// </summary>
public sealed class ApiTrailService(TrailApiClient api, IAuthService auth) : ITrailService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly List<Trail> _trails = [];
    private readonly List<TrailActivity> _activities = [];

    public event Action? OnStateChanged;

    public TrailActivity? ActiveHike { get; private set; }
    public bool IsRecording => ActiveHike is not null;
    public bool IsPaused { get; private set; }

    public bool UseMetricUnits { get; set; }
    public bool OfflineMapsEnabled { get; set; } = true;
    public string? LastConnectionError { get; private set; }

    public async Task RefreshAsync(CancellationToken ct = default)
    {
        try
        {
            var savedIds = LoadSavedTrailIds();
            var dtos = await api.GetTrailsAsync(null, ct);
            _trails.Clear();
            foreach (var dto in dtos)
            {
                var mapped = MapTrail(dto);
                mapped.IsSaved = savedIds.Contains(mapped.DatabaseId);
                _trails.Add(mapped);
            }

            ReloadActivitiesFromPreferences();
            LastConnectionError = null;
            NotifyStateChanged();
        }
        catch (Exception ex)
        {
            LastConnectionError = $"Cannot reach TrailTrkr.Api ({api.BaseUrl}): {ex.Message}";
            NotifyStateChanged();
        }
    }

    public IReadOnlyList<Trail> GetTrails(string? searchQuery = null, TrailDifficulty? difficulty = null, bool savedOnly = false)
    {
        IEnumerable<Trail> query = _trails;

        if (savedOnly)
            query = query.Where(t => t.IsSaved);

        if (difficulty.HasValue)
            query = query.Where(t => t.Difficulty == difficulty.Value);

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var term = searchQuery.Trim();
            query = query.Where(t =>
                t.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.ParkOrRegion.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Tags.Any(tag => tag.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        return query.ToList();
    }

    public Trail? GetTrailById(string id) =>
        _trails.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));

    public Trail? GetTrailByDatabaseId(Guid databaseId) =>
        _trails.FirstOrDefault(t => t.DatabaseId == databaseId);

    public void ToggleSaveTrail(string trailId) => _ = ToggleSaveTrailAsync(trailId);

    public Task ToggleSaveTrailAsync(string trailId, CancellationToken ct = default)
    {
        var trail = GetTrailById(trailId);
        if (trail is null) return Task.CompletedTask;

        if (!auth.IsAuthenticated)
        {
            LastConnectionError = "Sign in to bookmark trails.";
            NotifyStateChanged();
            return Task.CompletedTask;
        }

        var savedIds = LoadSavedTrailIds();
        if (!savedIds.Add(trail.DatabaseId))
            savedIds.Remove(trail.DatabaseId);

        SaveTrailIds(savedIds);
        trail.IsSaved = savedIds.Contains(trail.DatabaseId);
        LastConnectionError = null;
        NotifyStateChanged();
        return Task.CompletedTask;
    }

    public void StartHike(string? trailId = null, string? customTrailName = null)
    {
        var trail = trailId is not null ? GetTrailById(trailId) : null;
        var resolvedName = !string.IsNullOrWhiteSpace(customTrailName)
            ? customTrailName.Trim()
            : trail?.Name ?? "Free GPS Hike";

        ActiveHike = new TrailActivity
        {
            TrailId = trailId,
            TrailName = resolvedName,
            StartTime = DateTime.Now,
            ElapsedTime = TimeSpan.Zero,
            DistanceMiles = 0.0,
            ElevationGainFeet = 0
        };
        IsPaused = false;
        NotifyStateChanged();
    }

    public void PauseHike()
    {
        if (ActiveHike is null || IsPaused) return;
        IsPaused = true;
        NotifyStateChanged();
    }

    public void ResumeHike()
    {
        if (ActiveHike is null || !IsPaused) return;
        IsPaused = false;
        NotifyStateChanged();
    }

    public void SimulateHikeStep()
    {
        if (ActiveHike is null || IsPaused) return;
        ActiveHike.ElapsedTime = ActiveHike.ElapsedTime.Add(TimeSpan.FromSeconds(1));
        ActiveHike.DistanceMiles = Math.Round(ActiveHike.DistanceMiles + 0.01, 2);
        if ((int)ActiveHike.ElapsedTime.TotalSeconds % 5 == 0)
            ActiveHike.ElevationGainFeet += 2;
        NotifyStateChanged();
    }

    public void TickElapsed()
    {
        if (ActiveHike is null || IsPaused) return;
        ActiveHike.ElapsedTime = ActiveHike.ElapsedTime.Add(TimeSpan.FromSeconds(1));
        NotifyStateChanged();
    }

    public void AddTrackDistance(double addedMiles, int addedElevationFeet)
    {
        if (ActiveHike is null || IsPaused) return;
        if (addedMiles > 0)
            ActiveHike.DistanceMiles = Math.Round(ActiveHike.DistanceMiles + addedMiles, 3);
        if (addedElevationFeet > 0)
            ActiveHike.ElevationGainFeet += addedElevationFeet;
        NotifyStateChanged();
    }

    public TrailActivity? FinishHike(string? notes = null) =>
        FinishHikeAsync(notes).GetAwaiter().GetResult();

    public Task<TrailActivity?> FinishHikeAsync(string? notes = null, CancellationToken ct = default)
    {
        if (ActiveHike is null) return Task.FromResult<TrailActivity?>(null);

        var completed = ActiveHike;
        completed.EndTime = DateTime.Now;
        if (!string.IsNullOrWhiteSpace(notes))
            completed.Notes = notes.Trim();

        _activities.Insert(0, completed);
        PersistActivitiesToPreferences();

        ActiveHike = null;
        IsPaused = false;
        NotifyStateChanged();
        return Task.FromResult<TrailActivity?>(completed);
    }

    public IReadOnlyList<TrailActivity> GetActivityHistory() => _activities;
    public IReadOnlyList<TrailReport> GetReportsForTrail(string trailId) => [];
    public IReadOnlyList<TrailReport> GetAllReports() => [];
    public void SubmitReport(TrailReport report) { }

    private string BookmarksKey => $"trailtrkr_bookmarks_{auth.CurrentUser?.Id:N}";
    private string ActivitiesKey => $"trailtrkr_activities_{auth.CurrentUser?.Id:N}";

    private HashSet<Guid> LoadSavedTrailIds()
    {
        if (!auth.IsAuthenticated || auth.CurrentUser is null)
            return [];

        var raw = Preferences.Default.Get<string?>(BookmarksKey, null);
        if (string.IsNullOrWhiteSpace(raw)) return [];
        try
        {
            return JsonSerializer.Deserialize<HashSet<Guid>>(raw, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private void SaveTrailIds(HashSet<Guid> ids)
    {
        if (!auth.IsAuthenticated || auth.CurrentUser is null) return;
        Preferences.Default.Set(BookmarksKey, JsonSerializer.Serialize(ids, JsonOptions));
    }

    private void ReloadActivitiesFromPreferences()
    {
        _activities.Clear();
        if (!auth.IsAuthenticated || auth.CurrentUser is null) return;

        var raw = Preferences.Default.Get<string?>(ActivitiesKey, null);
        if (string.IsNullOrWhiteSpace(raw)) return;

        try
        {
            var items = JsonSerializer.Deserialize<List<HikeActivityDto>>(raw, JsonOptions) ?? [];
            foreach (var a in items)
            {
                _activities.Add(new TrailActivity
                {
                    Id = a.Id,
                    TrailId = a.TrailId,
                    TrailName = a.TrailName,
                    StartTime = a.StartTime.ToLocalTime(),
                    EndTime = a.EndTime?.ToLocalTime(),
                    ElapsedTime = TimeSpan.FromSeconds(a.ElapsedSeconds),
                    DistanceMiles = a.DistanceMiles,
                    ElevationGainFeet = a.ElevationGainFeet,
                    Notes = a.Notes
                });
            }
        }
        catch
        {
            _activities.Clear();
        }
    }

    private void PersistActivitiesToPreferences()
    {
        if (!auth.IsAuthenticated || auth.CurrentUser is null) return;

        var dtos = _activities.Select(a => new HikeActivityDto(
            a.Id,
            a.TrailId,
            a.TrailName,
            a.StartTime.ToUniversalTime(),
            (a.EndTime ?? DateTime.Now).ToUniversalTime(),
            (int)a.ElapsedTime.TotalSeconds,
            a.DistanceMiles,
            a.ElevationGainFeet,
            a.Notes)).ToList();

        Preferences.Default.Set(ActivitiesKey, JsonSerializer.Serialize(dtos, JsonOptions));
    }

    private static Trail MapTrail(TrailContractDto dto) => new()
    {
        DatabaseId = dto.Id,
        Id = string.IsNullOrWhiteSpace(dto.Slug) ? dto.Id.ToString("D") : dto.Slug,
        Name = dto.Name,
        ParkOrRegion = dto.ParkOrRegion ?? string.Empty,
        Description = dto.Description ?? string.Empty,
        DistanceMiles = dto.LengthMiles.HasValue ? (double)dto.LengthMiles.Value : 0.0,
        ElevationGainFeet = dto.ElevationGainFeet,
        EstimatedDurationMinutes = dto.EstimatedDurationMinutes,
        Difficulty = (TrailDifficulty)Math.Clamp((int)dto.Difficulty, 0, 3),
        Status = (TrailConditionStatus)Math.Clamp(dto.ConditionStatus, 0, 2),
        Rating = dto.Rating,
        ReviewCount = dto.ReviewCount,
        Tags = [.. dto.Tags],
        IsOfficial = dto.IsOfficial,
        IsSaved = dto.IsSaved,
        Latitude = dto.Trailhead.Latitude,
        Longitude = dto.Trailhead.Longitude,
        RouteCoordinates = dto.Path?.Coordinates ?? []
    };

    private void NotifyStateChanged() => OnStateChanged?.Invoke();
}
