using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Services;

public sealed record PhotoUploadInput(
    byte[] Bytes,
    string? FileName,
    string ContentType);

public interface IReportRepository
{
    event Action? OnReportsChanged;

    Guid CurrentUserId { get; }
    string CurrentUserDisplayName { get; }

    Task<IReadOnlyList<ReportTypeDto>> GetReportTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ReportStatusDto>> GetReportStatusesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ConditionTypeDto>> GetConditionTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SpeciesDto>> SearchSpeciesAsync(string? query = null, CancellationToken ct = default);
    Task<IReadOnlyList<SafetyFactorDto>> GetSafetyFactorsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ReportDto>> GetReportsForTrailAsync(Guid trailId, CancellationToken ct = default);
    Task<IReadOnlyList<ReportDto>> GetAllVisibleReportsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<OfficialTrailNoticeDto>> GetNoticesForTrailAsync(Guid trailId, CancellationToken ct = default);
    Task<TrailSafetyAssessmentDto?> GetLatestSafetyAssessmentAsync(Guid trailId, CancellationToken ct = default);

    Task<ReportSubmissionResult> SubmitWildlifeObservationAsync(
        CreateWildlifeObservationRequest request,
        IReadOnlyList<PhotoUploadInput>? photos = null,
        CancellationToken ct = default);

    Task<ReportSubmissionResult> SubmitTrailConditionAsync(
        CreateTrailConditionRequest request,
        IReadOnlyList<PhotoUploadInput>? photos = null,
        CancellationToken ct = default);

    Task<ReportDto> SubmitReviewDecisionAsync(
        Guid reportId,
        SubmitReviewDecisionRequest decision,
        CancellationToken ct = default);
}
