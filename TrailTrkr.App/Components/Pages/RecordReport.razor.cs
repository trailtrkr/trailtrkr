using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Media;
using TrailTrkr.App.Models;
using TrailTrkr.App.Services;
using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Components.Pages;

public partial class RecordReport
{
    private sealed record StagedPhoto(
        byte[] Bytes,
        string? FileName,
        string ContentType,
        string PreviewDataUrl);

    [SupplyParameterFromQuery(Name = "trailId")]
    public string? QueryTrailId { get; set; }

    [SupplyParameterFromQuery(Name = "custom")]
    public Guid? QueryCustomId { get; set; }

    private IReadOnlyList<Trail> _trails = [];
    private IReadOnlyList<CustomTrail> _customTrails = [];
    private IReadOnlyList<ReportTypeDto> _reportTypes = [];
    private IReadOnlyList<ConditionTypeDto> _conditionTypes = [];
    private IReadOnlyList<SpeciesDto> _filteredSpecies = [];

    private readonly List<StagedPhoto> _photos = [];
    private string _selectedReportTypeCode = ReportTypeCodes.WildlifeObservation;
    private string _selectedTrailKey = string.Empty;
    private Guid? _selectedConditionTypeId;

    private string _speciesQuery = string.Empty;
    private Guid? _selectedSpeciesId;
    private SpeciesDto? _selectedSpecies;
    private string _tentativeSpeciesName = string.Empty;
    private int? _observationCount;
    private string _notes = string.Empty;
    private string _conditionDescription = string.Empty;

    private ReportVisibility _visibility = ReportVisibility.Public;
    private bool _isAnonymous;
    private Guid _submissionRequestId = Guid.NewGuid();

    private bool _capturingPhoto;
    private bool _submitting;
    private bool _disposed;
    private string? _errorMessage;
    private ReportSubmissionResult? _submittedResult;
    private string? _submittedReturnUrl;

    private string CurrentCoordinateLabel
    {
        get
        {
            var pt = ResolveLocationPoint();
            if (pt is null)
                return "Location unavailable — enable GPS or select a trail";

            var ns = pt.Latitude >= 0 ? "N" : "S";
            var ew = pt.Longitude >= 0 ? "E" : "W";
            var source = LocationService.CurrentLocation is not null ? "Live GPS" : "Trailhead fallback";
            return $"{Math.Abs(pt.Latitude):0.0000}° {ns}, {Math.Abs(pt.Longitude):0.0000}° {ew} ({source})";
        }
    }

    protected override async Task OnInitializedAsync()
    {
        if (!AuthService.IsAuthenticated) return;

        if (TrailService.GetTrails().Count == 0)
            await TrailService.RefreshAsync();

        _trails = TrailService.GetTrails();
        try
        {
            _customTrails = await CustomTrails.ListAsync();
            _reportTypes = await ReportRepo.GetReportTypesAsync();
            _conditionTypes = await ReportRepo.GetConditionTypesAsync();
            _filteredSpecies = await ReportRepo.SearchSpeciesAsync();
        }
        catch (Exception ex)
        {
            _errorMessage = $"Could not load catalog from TrailTrkr.Api: {ex.Message}";
        }

        _selectedConditionTypeId = _conditionTypes.FirstOrDefault()?.Id;

        AutoFillSelectedTrail();

        TrailService.OnStateChanged += HandleStateChanged;
        LocationService.OnLocationChanged += HandleStateChanged;
        _ = LocationService.EnsurePermissionAndStartAsync();
    }

    protected override void OnParametersSet()
    {
        AutoFillSelectedTrail();
    }

    private void AutoFillSelectedTrail()
    {
        if (QueryCustomId is Guid customId)
        {
            _selectedTrailKey = $"custom:{customId}";
            return;
        }

        if (!string.IsNullOrWhiteSpace(QueryTrailId))
        {
            _selectedTrailKey = $"catalog:{QueryTrailId}";
            return;
        }

        if (TrailService.IsRecording && TrailService.ActiveHike is { } active)
        {
            if (string.IsNullOrWhiteSpace(active.TrailId))
            {
                _selectedTrailKey = "freehike";
            }
            else if (active.TrailId.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
            {
                _selectedTrailKey = active.TrailId;
            }
            else
            {
                _selectedTrailKey = $"catalog:{active.TrailId}";
            }
            return;
        }

        if (string.IsNullOrEmpty(_selectedTrailKey) && _trails.Count > 0)
            _selectedTrailKey = $"catalog:{_trails[0].Id}";
    }

    private void SelectReportType(string code)
    {
        _selectedReportTypeCode = code;
        _errorMessage = null;
        if (code != ReportTypeCodes.WildlifeObservation)
            _photos.Clear();
        if (code == ReportTypeCodes.TrailCondition
            && (_selectedTrailKey == "freehike" || string.IsNullOrWhiteSpace(_selectedTrailKey)))
        {
            if (_trails.Count > 0)
                _selectedTrailKey = $"catalog:{_trails[0].Id}";
            else if (_customTrails.Count > 0)
                _selectedTrailKey = $"custom:{_customTrails[0].Id}";
        }
    }

    private async Task OnSpeciesSearchInputAsync(ChangeEventArgs e)
    {
        _speciesQuery = e.Value?.ToString() ?? string.Empty;
        _filteredSpecies = await ReportRepo.SearchSpeciesAsync(_speciesQuery);
    }

    private void SelectSpecies(SpeciesDto sp)
    {
        _selectedSpeciesId = sp.Id;
        _selectedSpecies = sp;
        _tentativeSpeciesName = string.Empty;
    }

    private void ClearSelectedSpecies()
    {
        _selectedSpeciesId = null;
        _selectedSpecies = null;
    }

    private async Task CaptureFromCameraAsync() => await CaptureMediaAsync(useCamera: true);
    private async Task PickFromLibraryAsync() => await CaptureMediaAsync(useCamera: false);

    private async Task CaptureMediaAsync(bool useCamera)
    {
        if (_capturingPhoto) return;
        _capturingPhoto = true;
        _errorMessage = null;

        try
        {
            if (useCamera && !MediaPicker.Default.IsCaptureSupported)
            {
                _errorMessage = "Camera capture is unavailable on this device. Use Gallery or Upload Image instead.";
                return;
            }

            if (useCamera)
            {
                var file = await MainThread.InvokeOnMainThreadAsync(() =>
                    MediaPicker.Default.CapturePhotoAsync(PhotoOptions("Capture Trail Discovery")));
                if (file is null) return;

                await using var stream = await file.OpenReadAsync();
                await StageStreamAsync(stream, file.FileName, file.ContentType);
            }
            else
            {
                var files = await MainThread.InvokeOnMainThreadAsync(() =>
                    MediaPicker.Default.PickPhotosAsync(PhotoOptions("Select Discovery Photos", selectionLimit: 4)));
                if (files is null || files.Count == 0) return;

                foreach (var file in files.Take(4))
                {
                    await using var stream = await file.OpenReadAsync();
                    await StageStreamAsync(stream, file.FileName, file.ContentType);
                }
            }
        }
        catch (PermissionException)
        {
            _errorMessage = "Camera/Photo permission is required. Allow access in device settings or use Upload Image.";
        }
        catch (FeatureNotSupportedException)
        {
            _errorMessage = "Native media picker is unavailable here. Use Upload Image below.";
        }
        catch (Exception ex)
        {
            _errorMessage = $"Could not capture photo: {ex.Message}";
        }
        finally
        {
            _capturingPhoto = false;
        }
    }

    // Phone cameras take 12 MP photos of 5-7 MB; 1920 px at quality 80 keeps the detail reviewers need
    // in a few hundred KB. Metadata is dropped so a photo's exact GPS position can't undo the masked
    // location of a sensitive sighting, so the camera's orientation is applied to the pixels first.
    private static MediaPickerOptions PhotoOptions(string title, int selectionLimit = 1) => new()
    {
        Title = title,
        MaximumWidth = 1920,
        MaximumHeight = 1920,
        CompressionQuality = 80,
        RotateImage = true,
        PreserveMetaData = false,
        SelectionLimit = selectionLimit,
    };

    private async Task HandleInputFileAsync(InputFileChangeEventArgs e)
    {
        _errorMessage = null;
        try
        {
            foreach (var file in e.GetMultipleFiles(4))
            {
                await using var stream = file.OpenReadStream(ApiMediaBlobStore.MaxFileSizeBytes);
                await StageStreamAsync(stream, file.Name, file.ContentType);
            }
        }
        catch (Exception ex)
        {
            _errorMessage = $"Could not read uploaded image: {ex.Message}";
        }
    }

    private async Task StageStreamAsync(Stream stream, string? fileName, string? contentType)
    {
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();
        if (bytes.Length == 0) return;
        if (bytes.Length > ApiMediaBlobStore.MaxFileSizeBytes)
        {
            _errorMessage = "Photo exceeds the 10 MB size limit.";
            return;
        }

        var mime = string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType;
        var preview = $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
        _photos.Add(new StagedPhoto(bytes, fileName, mime, preview));
    }

    private void RemovePhoto(int index)
    {
        if (index >= 0 && index < _photos.Count)
            _photos.RemoveAt(index);
    }

    private async Task RefreshGpsAsync()
    {
        await LocationService.RefreshLocationAsync();
    }

    private async Task SubmitReportAsync()
    {
        if (_submitting) return;
        _submitting = true;
        _errorMessage = null;
        _submittedResult = null;

        try
        {
            var (trailDbId, returnUrl) = ResolveSelectedTrailTarget();
            var location = ResolveLocationPoint();
            if (location is null || !location.IsValid())
                throw new ArgumentException("Location is unavailable. Enable GPS (tap Refresh GPS) or select a catalog/custom trail.");
            var uploads = _photos
                .Select(p => new PhotoUploadInput(p.Bytes, p.FileName, p.ContentType))
                .ToList();

            if (_selectedReportTypeCode == ReportTypeCodes.WildlifeObservation)
            {
                var req = new CreateWildlifeObservationRequest(
                    SubmissionRequestId: _submissionRequestId,
                    TrailId: trailDbId,
                    SpeciesId: _selectedSpeciesId,
                    TentativeSpeciesName: _selectedSpeciesId is null ? _tentativeSpeciesName : null,
                    Count: _observationCount,
                    ObservedAt: DateTime.UtcNow,
                    Location: location,
                    Notes: _notes,
                    Visibility: _visibility,
                    IsAnonymous: _isAnonymous,
                    IsSensitive: false,
                    IsInvasive: false);

                _submittedResult = await ReportRepo.SubmitWildlifeObservationAsync(req, uploads);
            }
            else
            {
                if (trailDbId is not Guid requiredTrailId)
                    throw new ArgumentException("Select an official or custom trail for trail break, weather, or landscape reports.");
                if (_selectedConditionTypeId is not Guid condTypeId)
                    throw new ArgumentException("Select a condition or phenomenon type.");

                var req = new CreateTrailConditionRequest(
                    SubmissionRequestId: _submissionRequestId,
                    TrailId: requiredTrailId,
                    ConditionTypeId: condTypeId,
                    Description: _conditionDescription,
                    Location: location,
                    ObservedAt: DateTime.UtcNow,
                    Visibility: _visibility,
                    IsAnonymous: _isAnonymous);

                _submittedResult = await ReportRepo.SubmitTrailConditionAsync(req);
            }

            _submittedReturnUrl = returnUrl;
            ResetDraftAfterSuccess();
        }
        catch (TrailApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            _errorMessage = "Please sign in as a TrailUser on the Profile tab before submitting a report.";
        }
        catch (Exception ex)
        {
            // Keep the same _submissionRequestId so retries remain idempotent per guide section 9.
            _errorMessage = ex.Message;
        }
        finally
        {
            _submitting = false;
        }
    }

    private void ResetDraftAfterSuccess()
    {
        _submissionRequestId = Guid.NewGuid();
        _photos.Clear();
        _notes = string.Empty;
        _conditionDescription = string.Empty;
        _tentativeSpeciesName = string.Empty;
        _observationCount = null;
        _selectedSpeciesId = null;
        _selectedSpecies = null;
    }

    private (Guid? TrailDatabaseId, string? ReturnUrl) ResolveSelectedTrailTarget()
    {
        if (_selectedTrailKey.StartsWith("catalog:", StringComparison.OrdinalIgnoreCase))
        {
            var slug = _selectedTrailKey["catalog:".Length..];
            var trail = TrailService.GetTrailById(slug);
            if (trail is not null)
                return (trail.DatabaseId, $"/trail/{Uri.EscapeDataString(trail.Id)}");
        }
        else if (_selectedTrailKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase)
                 && Guid.TryParse(_selectedTrailKey["custom:".Length..], out var customId))
        {
            var custom = _customTrails.FirstOrDefault(t => t.Id == customId);
            if (custom is not null)
                return (custom.Id, $"/custom-trail/{custom.Id}");
        }

        return (null, null);
    }

    private GeoPointDto? ResolveLocationPoint()
    {
        if (LocationService.CurrentLocation is { } pos)
            return new GeoPointDto(pos.Latitude, pos.Longitude);

        if (_selectedTrailKey.StartsWith("catalog:", StringComparison.OrdinalIgnoreCase))
        {
            var trail = TrailService.GetTrailById(_selectedTrailKey["catalog:".Length..]);
            if (trail is not null)
                return new GeoPointDto(trail.Latitude, trail.Longitude);
        }
        else if (_selectedTrailKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase)
                 && Guid.TryParse(_selectedTrailKey["custom:".Length..], out var customId))
        {
            var custom = _customTrails.FirstOrDefault(t => t.Id == customId);
            if (custom?.Geometry.Coordinates.Length > 0)
            {
                var pt = custom.Geometry.Coordinates[0];
                return new GeoPointDto(pt[1], pt[0]);
            }
        }

        return null;
    }

    private static string FormatBytes(long bytes) => bytes >= 1024 * 1024
        ? $"{bytes / (1024.0 * 1024.0):0.1} MB"
        : $"{Math.Max(1, bytes / 1024)} KB";

    private void HandleStateChanged()
    {
        if (!_disposed) _ = InvokeAsync(() => { if (!_disposed) StateHasChanged(); });
    }

    public void Dispose()
    {
        _disposed = true;
        TrailService.OnStateChanged -= HandleStateChanged;
        LocationService.OnLocationChanged -= HandleStateChanged;
    }
}
