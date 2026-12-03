using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Services;

public sealed class ApiReportRepository(TrailApiClient api, IAuthService auth) : IReportRepository
{
    public event Action? OnReportsChanged;

    public Guid CurrentUserId => auth.CurrentUser?.Id ?? Guid.Empty;
    public string CurrentUserDisplayName => auth.CurrentUser?.DisplayName ?? "Guest";

    public Task<IReadOnlyList<ReportTypeDto>> GetReportTypesAsync(CancellationToken ct = default) =>
        api.GetReportTypesAsync(ct);

    public Task<IReadOnlyList<ReportStatusDto>> GetReportStatusesAsync(CancellationToken ct = default) =>
        api.GetReportStatusesAsync(ct);

    public Task<IReadOnlyList<ConditionTypeDto>> GetConditionTypesAsync(CancellationToken ct = default) =>
        api.GetConditionTypesAsync(ct);

    public Task<IReadOnlyList<SpeciesDto>> SearchSpeciesAsync(string? query = null, CancellationToken ct = default) =>
        api.SearchSpeciesAsync(query, ct);

    public Task<IReadOnlyList<SafetyFactorDto>> GetSafetyFactorsAsync(CancellationToken ct = default) =>
        api.GetSafetyFactorsAsync(ct);

    public Task<IReadOnlyList<ReportDto>> GetReportsForTrailAsync(Guid trailId, CancellationToken ct = default) =>
        api.GetTrailReportsAsync(trailId, ct);

    public Task<IReadOnlyList<ReportDto>> GetAllVisibleReportsAsync(CancellationToken ct = default) =>
        api.GetAllReportsAsync(ct);

    public Task<IReadOnlyList<OfficialTrailNoticeDto>> GetNoticesForTrailAsync(Guid trailId, CancellationToken ct = default) =>
        api.GetTrailNoticesAsync(trailId, ct);

    public Task<TrailSafetyAssessmentDto?> GetLatestSafetyAssessmentAsync(Guid trailId, CancellationToken ct = default) =>
        api.GetTrailSafetyAsync(trailId, ct);

    public async Task<ReportSubmissionResult> SubmitWildlifeObservationAsync(
        CreateWildlifeObservationRequest request,
        IReadOnlyList<PhotoUploadInput>? photos = null,
        CancellationToken ct = default)
    {
        var payloads = photos?.Select(p => new ApiPhotoPayload(p.Bytes, p.FileName, p.ContentType)).ToList();
        var result = await api.SubmitWildlifeObservationAsync(request, payloads, ct);
        OnReportsChanged?.Invoke();
        return result;
    }

    public async Task<ReportSubmissionResult> SubmitTrailConditionAsync(
        CreateTrailConditionRequest request,
        IReadOnlyList<PhotoUploadInput>? photos = null,
        CancellationToken ct = default)
    {
        var payloads = photos?.Select(p => new ApiPhotoPayload(p.Bytes, p.FileName, p.ContentType)).ToList();
        var result = await api.SubmitTrailConditionAsync(request, payloads, ct);
        OnReportsChanged?.Invoke();
        return result;
    }

    public async Task<ReportDto> SubmitReviewDecisionAsync(
        Guid reportId,
        SubmitReviewDecisionRequest decision,
        CancellationToken ct = default)
    {
        await api.SubmitReviewDecisionAsync(reportId, decision, ct);
        var reports = await api.GetAllReportsAsync(ct);
        OnReportsChanged?.Invoke();
        return reports.First(r => r.Id == reportId);
    }
}
