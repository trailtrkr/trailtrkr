using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Shared.Api;

public sealed class TrailApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

public sealed record ApiPhotoPayload(byte[] Bytes, string? FileName, string ContentType);

/// <summary>
/// Typed HTTP client aligned with the TrailTrkr Database &amp; API Integration Guide (/api/v1).
/// Connects mobile and web clients to the hosted TrailTrkr.Api database backend.
/// </summary>
public sealed class TrailApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private Uri? _baseUri = http.BaseAddress;
    private string? _bearerToken;

    public string BaseUrl => _baseUri?.ToString().TrimEnd('/') ?? string.Empty;
    public bool HasBearerToken => !string.IsNullOrWhiteSpace(_bearerToken);

    public void SetBaseUrl(string baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new ArgumentException("API server URL cannot be empty.");

        var normalized = baseUrl.Trim();
        if (!normalized.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "http://" + normalized;
        }
        if (!normalized.EndsWith('/'))
            normalized += "/";

        _baseUri = new Uri(normalized, UriKind.Absolute);
    }

    public void SetBearerToken(string? accessToken)
    {
        _bearerToken = string.IsNullOrWhiteSpace(accessToken) ? null : accessToken.Trim();
    }

    private Uri BuildUri(string relativePath)
    {
        if (_baseUri is null)
            throw new InvalidOperationException("API base URL is not configured.");
        return new Uri(_baseUri, relativePath);
    }

    private Task<HttpResponseMessage> SendRequestAsync(
        HttpMethod method,
        string relativePath,
        HttpContent? content = null,
        CancellationToken ct = default)
    {
        var request = new HttpRequestMessage(method, BuildUri(relativePath)) { Content = content };
        if (_bearerToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _bearerToken);
        return http.SendAsync(request, ct);
    }

    public async Task<bool> CheckHealthAsync(CancellationToken ct = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(5));
        using var response = await SendRequestAsync(HttpMethod.Get, "api/v1/report-types", ct: cts.Token);
        return response.IsSuccessStatusCode;
    }

    // -------------------------------------------------------------------------
    // Authentication (TrailUser registration & JWT login)
    // -------------------------------------------------------------------------

    public async Task<AuthTokenResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Post, "api/v1/auth/register", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonOptions, ct))!;
    }

    public async Task<AuthTokenResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Post, "api/v1/auth/login", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonOptions, ct))!;
    }

    public async Task<AuthenticatedUserDto?> GetCurrentUserAsync(CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Get, "api/v1/auth/me", ct: ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return null;
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<AuthenticatedUserDto>(JsonOptions, ct);
    }

    // -------------------------------------------------------------------------
    // Trails & Bookmarks
    // -------------------------------------------------------------------------

    public async Task<IReadOnlyList<TrailContractDto>> GetTrailsAsync(string? query = null, CancellationToken ct = default)
    {
        var path = string.IsNullOrWhiteSpace(query)
            ? "api/v1/trails"
            : $"api/v1/trails?q={Uri.EscapeDataString(query.Trim())}";
        return await GetRequiredAsync<IReadOnlyList<TrailContractDto>>(path, ct) ?? [];
    }

    public async Task<TrailContractDto?> GetTrailAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Get, $"api/v1/trails/{id}", ct: ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<TrailContractDto>(JsonOptions, ct);
    }

    // -------------------------------------------------------------------------
    // Reports, Reference Data, Notices & Safety
    // -------------------------------------------------------------------------

    public async Task<IReadOnlyList<ReportDto>> GetTrailReportsAsync(Guid trailId, CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<ReportDto>>($"api/v1/trails/{trailId}/reports", ct) ?? [];

    public async Task<IReadOnlyList<ReportDto>> GetAllReportsAsync(CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<ReportDto>>("api/v1/reports", ct) ?? [];

    public async Task<IReadOnlyList<OfficialTrailNoticeDto>> GetTrailNoticesAsync(Guid trailId, CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<OfficialTrailNoticeDto>>($"api/v1/trails/{trailId}/notices", ct) ?? [];

    public async Task<TrailSafetyAssessmentDto?> GetTrailSafetyAsync(Guid trailId, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Get, $"api/v1/trails/{trailId}/safety", ct: ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<TrailSafetyAssessmentDto>(JsonOptions, ct);
    }

    public async Task<IReadOnlyList<SpeciesDto>> SearchSpeciesAsync(string? query = null, CancellationToken ct = default)
    {
        var path = string.IsNullOrWhiteSpace(query)
            ? "api/v1/species"
            : $"api/v1/species?q={Uri.EscapeDataString(query.Trim())}";
        return await GetRequiredAsync<IReadOnlyList<SpeciesDto>>(path, ct) ?? [];
    }

    public async Task<IReadOnlyList<ConditionTypeDto>> GetConditionTypesAsync(CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<ConditionTypeDto>>("api/v1/condition-types", ct) ?? [];

    public async Task<IReadOnlyList<ReportTypeDto>> GetReportTypesAsync(CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<ReportTypeDto>>("api/v1/report-types", ct) ?? [];

    public async Task<IReadOnlyList<ReportStatusDto>> GetReportStatusesAsync(CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<ReportStatusDto>>("api/v1/report-statuses", ct) ?? [];

    public async Task<IReadOnlyList<SafetyFactorDto>> GetSafetyFactorsAsync(CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<SafetyFactorDto>>("api/v1/safety-factors", ct) ?? [];

    public async Task<ReportSubmissionResult> SubmitWildlifeObservationAsync(
        CreateWildlifeObservationRequest request,
        IReadOnlyList<ApiPhotoPayload>? photos = null,
        CancellationToken ct = default)
    {
        HttpContent content = (photos is null || photos.Count == 0)
            ? JsonContent.Create(request, options: JsonOptions)
            : BuildMultipartForm(request, photos);

        using (content)
        using (var response = await SendRequestAsync(HttpMethod.Post, "api/v1/observations", content, ct))
        {
            await EnsureSuccessAsync(response, ct);
            return (await response.Content.ReadFromJsonAsync<ReportSubmissionResult>(JsonOptions, ct))!;
        }
    }

    public async Task<ReportSubmissionResult> SubmitTrailConditionAsync(
        CreateTrailConditionRequest request,
        IReadOnlyList<ApiPhotoPayload>? photos = null,
        CancellationToken ct = default)
    {
        HttpContent content = (photos is null || photos.Count == 0)
            ? JsonContent.Create(request, options: JsonOptions)
            : BuildMultipartForm(request, photos);

        using (content)
        using (var response = await SendRequestAsync(HttpMethod.Post, "api/v1/conditions", content, ct))
        {
            await EnsureSuccessAsync(response, ct);
            return (await response.Content.ReadFromJsonAsync<ReportSubmissionResult>(JsonOptions, ct))!;
        }
    }

    public async Task<byte[]?> GetMediaBytesByObjectKeyAsync(string objectKey, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Get, $"api/v1/media/by-key?key={Uri.EscapeDataString(objectKey)}", ct: ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReportReviewDto>> GetReportReviewsAsync(Guid reportId, CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<ReportReviewDto>>($"api/v1/reports/{reportId}/reviews", ct) ?? [];

    public async Task SubmitReviewDecisionAsync(Guid observationId, SubmitReviewDecisionRequest decision, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Post, $"api/v1/reviews/{observationId}/decisions", JsonContent.Create(decision, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
    }

    // -------------------------------------------------------------------------
    // Custom Trails & Hike Activities
    // -------------------------------------------------------------------------

    public async Task<IReadOnlyList<CustomTrailContractDto>> GetCustomTrailsAsync(CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<CustomTrailContractDto>>("api/v1/custom-trails", ct) ?? [];

    public async Task<CustomTrailContractDto?> GetCustomTrailAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Get, $"api/v1/custom-trails/{id}", ct: ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<CustomTrailContractDto>(JsonOptions, ct);
    }

    public async Task<CustomTrailContractDto> CreateCustomTrailAsync(SaveCustomTrailRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Post, "api/v1/custom-trails", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<CustomTrailContractDto>(JsonOptions, ct))!;
    }

    public async Task<CustomTrailContractDto> UpdateCustomTrailAsync(Guid id, UpdateCustomTrailRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Put, $"api/v1/custom-trails/{id}", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<CustomTrailContractDto>(JsonOptions, ct))!;
    }

    public async Task DeleteCustomTrailAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Delete, $"api/v1/custom-trails/{id}", ct: ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return;
        await EnsureSuccessAsync(response, ct);
    }

    public async Task ClearCustomTrailsAsync(CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Delete, "api/v1/custom-trails", ct: ct);
        await EnsureSuccessAsync(response, ct);
    }

    // -------------------------------------------------------------------------
    // Admin: users & roles (Admin role required)
    // -------------------------------------------------------------------------

    public async Task<IReadOnlyList<AuthenticatedUserDto>> GetUsersAsync(CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<AuthenticatedUserDto>>("api/v1/admin/users", ct) ?? [];

    /// <summary>Replaces a user's roles and returns the updated user.</summary>
    public async Task<AuthenticatedUserDto> UpdateUserRolesAsync(Guid userId, UpdateUserRolesRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Put, $"api/v1/admin/users/{userId}/roles", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<AuthenticatedUserDto>(JsonOptions, ct))!;
    }

    public async Task<ConditionTypeDto> CreateConditionTypeAsync(ConditionTypeRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Post, "api/v1/admin/condition-types", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<ConditionTypeDto>(JsonOptions, ct))!;
    }

    public async Task<ConditionTypeDto> UpdateConditionTypeAsync(Guid id, ConditionTypeRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Put, $"api/v1/admin/condition-types/{id}", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<ConditionTypeDto>(JsonOptions, ct))!;
    }

    public async Task DeleteConditionTypeAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Delete, $"api/v1/admin/condition-types/{id}", ct: ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return;
        await EnsureSuccessAsync(response, ct);
    }

    public async Task<IReadOnlyList<SpeciesDto>> GetAdminSpeciesAsync(CancellationToken ct = default) =>
        await GetRequiredAsync<IReadOnlyList<SpeciesDto>>("api/v1/admin/species", ct) ?? [];

    public async Task<SpeciesDto> CreateSpeciesAsync(SpeciesRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Post, "api/v1/admin/species", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<SpeciesDto>(JsonOptions, ct))!;
    }

    public async Task<SpeciesDto> UpdateSpeciesAsync(Guid id, SpeciesRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Put, $"api/v1/admin/species/{id}", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<SpeciesDto>(JsonOptions, ct))!;
    }

    public async Task DeleteSpeciesAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Delete, $"api/v1/admin/species/{id}", ct: ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return;
        await EnsureSuccessAsync(response, ct);
    }

    // -------------------------------------------------------------------------
    // City: official city trails (City or Admin role required)
    // -------------------------------------------------------------------------

    public async Task<TrailContractDto> CreateCityTrailAsync(CityTrailRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Post, "api/v1/city/trails", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<TrailContractDto>(JsonOptions, ct))!;
    }

    public async Task<TrailContractDto> UpdateCityTrailAsync(Guid id, CityTrailRequest request, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Put, $"api/v1/city/trails/{id}", JsonContent.Create(request, options: JsonOptions), ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<TrailContractDto>(JsonOptions, ct))!;
    }

    /// <summary>Copies a shared community trail into the catalog and returns the new catalog trail.</summary>
    public async Task<TrailContractDto> PromoteCommunityTrailAsync(Guid customTrailId, CancellationToken ct = default)
    {
        using var response = await SendRequestAsync(
            HttpMethod.Post, $"api/v1/city/community-trails/{customTrailId}/promote", ct: ct);
        await EnsureSuccessAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync<TrailContractDto>(JsonOptions, ct))!;
    }

    private static MultipartFormDataContent BuildMultipartForm<T>(T metadata, IReadOnlyList<ApiPhotoPayload> photos)
    {
        var form = new MultipartFormDataContent();
        form.Add(JsonContent.Create(metadata, options: JsonOptions), "metadata");
        for (int i = 0; i < photos.Count; i++)
        {
            var photo = photos[i];
            var fileContent = new ByteArrayContent(photo.Bytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(photo.ContentType) ? "image/jpeg" : photo.ContentType);
            form.Add(fileContent, "media", photo.FileName ?? $"photo_{i + 1}.jpg");
        }
        return form;
    }

    private async Task<T?> GetRequiredAsync<T>(string path, CancellationToken ct)
    {
        using var response = await SendRequestAsync(HttpMethod.Get, path, ct: ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;

        var detail = await TryReadProblemDetailAsync(response, ct);
        var message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => detail ?? "Please check the submitted fields.",
            HttpStatusCode.RequestEntityTooLarge => "Photo exceeds the maximum upload size limit.",
            HttpStatusCode.Unauthorized => "Please sign in to perform this action.",
            HttpStatusCode.Forbidden => "You do not have permission for this action.",
            HttpStatusCode.NotFound => "The requested trail or report was not found.",
            HttpStatusCode.Conflict or HttpStatusCode.PreconditionFailed => detail ?? "This item was updated elsewhere. Refresh and try again.",
            HttpStatusCode.InternalServerError or HttpStatusCode.ServiceUnavailable => "Service temporarily unavailable. Your submissionRequestId can be retried safely.",
            _ => detail ?? $"Request failed ({(int)response.StatusCode})."
        };

        throw new TrailApiException(response.StatusCode, message);
    }

    private static async Task<string?> TryReadProblemDetailAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                return detail.GetString();
            if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                return title.GetString();
        }
        catch { }
        return null;
    }
}
