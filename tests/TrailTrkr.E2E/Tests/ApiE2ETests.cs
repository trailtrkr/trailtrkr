using System.Diagnostics;
using System.Net;
using System.Text;
using TrailTrkr.E2E.Infrastructure;
using TrailTrkr.Shared.Contracts;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Tests;

[Trait("Category", "API")]
public sealed class ApiE2ETests(ITestOutputHelper output) : IDisposable
{
    private readonly ApiTestHelper _helper = new();
    private readonly HttpClient _rawHttp = new()
    {
        BaseAddress = new Uri(E2EConfig.ApiBaseUrl.TrimEnd('/') + "/"),
        Timeout = TimeSpan.FromSeconds(20)
    };

    [Fact(DisplayName = "[TC-01][TC-65][TC-68][FR-01][NFR-01][NFR-04] GET /api/v1/trails lists and searches trails")]
    public async Task TrailsCatalog_ListAndSearch_Succeeds()
    {
        var api = _helper.CreateClient();
        var trails = await WebDomHelpers.MeasureForNfrAsync(
            output, "TC-01/TC-68", "NFR-04", 3_000, () => api.GetTrailsAsync());

        Assert.NotEmpty(trails);

        var firstTerm = trails[0].Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        var filtered = await WebDomHelpers.MeasureForNfrAsync(
            output, "TC-01-search", "NFR-01", 3_000, () => api.GetTrailsAsync(firstTerm));

        Assert.NotEmpty(filtered);
        output.WriteLine($"Catalog count={trails.Count}, search('{firstTerm}') count={filtered.Count}");
    }

    [Fact(DisplayName = "[TC-04][TC-06][TC-07][FR-04][FR-06][FR-07] Trail detail, notices, safety, and reports contracts")]
    public async Task TrailSubresources_ReturnValidContracts()
    {
        var api = _helper.CreateClient();
        var trails = await api.GetTrailsAsync();
        Assert.NotEmpty(trails);

        var trailId = trails[0].Id;
        var detail = await api.GetTrailAsync(trailId);
        var notices = await api.GetTrailNoticesAsync(trailId);
        var safety = await api.GetTrailSafetyAsync(trailId);
        var reports = await api.GetTrailReportsAsync(trailId);

        Assert.NotNull(detail);
        Assert.Equal(trailId, detail!.Id);
        Assert.NotNull(notices);
        Assert.NotNull(reports);
        output.WriteLine($"Trail={detail.Name}, notices={notices.Count}, safety={(safety is null ? "null" : safety.Score?.ToString("0.00"))}, reports={reports.Count}");
    }

    [Fact(DisplayName = "[TC-15][TC-25][FR-15][FR-25] Reference tables (species, report-types, condition-types, statuses, safety-factors)")]
    public async Task ReferenceDataEndpoints_ReturnExpectedDefinitions()
    {
        var api = _helper.CreateClient();
        var species = await api.SearchSpeciesAsync();
        var reportTypes = await api.GetReportTypesAsync();
        var conditionTypes = await api.GetConditionTypesAsync();
        var statuses = await api.GetReportStatusesAsync();
        var factors = await api.GetSafetyFactorsAsync();

        Assert.True(reportTypes.Count >= 2, "Expected WildlifeObservation and TrailCondition report types");
        Assert.NotEmpty(conditionTypes);
        Assert.NotEmpty(statuses);
        Assert.NotNull(species);
        Assert.NotNull(factors);
    }

    [Fact(DisplayName = "[TC-73][FR-53] Invalid login returns HTTP 401")]
    public async Task Login_InvalidCredentials_Returns401()
    {
        var sw = Stopwatch.StartNew();
        using var body = new StringContent(
            """{"email":"nonexistent.e2e@trailtrkr.local","password":"InvalidPassword123!"}""",
            Encoding.UTF8, "application/json");
        using var res = await _rawHttp.PostAsync("api/v1/auth/login", body);
        sw.Stop();

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        output.WriteLine($"[METRIC] TC-73 invalid login rejected in {sw.ElapsedMilliseconds}ms");
    }

    [Fact(DisplayName = "[TC-41][TC-48][TC-75][FR-41][FR-48] Protected reviewer, admin, export, and submission endpoints enforce auth (401/403)")]
    public async Task ProtectedEndpoints_Unauthenticated_Return401Or403()
    {
        var gets = new[]
        {
            "api/v1/auth/me",
            "api/v1/admin/users",
            "api/v1/admin/species",
            "api/v1/exports/observations"
        };

        foreach (var path in gets)
        {
            using var res = await _rawHttp.GetAsync(path);
            Assert.True(
                res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden,
                $"GET {path} expected 401/403, got {(int)res.StatusCode}");
        }

        var posts = new[]
        {
            "api/v1/observations",
            "api/v1/conditions",
            "api/v1/reviews/00000000-0000-0000-0000-000000000000/decisions"
        };

        foreach (var path in posts)
        {
            using var content = new StringContent("{}", Encoding.UTF8, "application/json");
            using var res = await _rawHttp.PostAsync(path, content);
            Assert.True(
                res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden,
                $"POST {path} expected 401/403, got {(int)res.StatusCode}");
        }
    }

    [Fact(DisplayName = "[TC-76] Nonexistent trail ID returns HTTP 404")]
    public async Task GetTrail_Nonexistent_Returns404()
    {
        using var res = await _rawHttp.GetAsync("api/v1/trails/00000000-0000-0000-0000-000000000099");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact(DisplayName = "[TC-77] POST /api/v1/observations without Content-Type rejects cleanly (401/415) instead of 500")]
    public async Task PostObservations_MissingContentType_ShouldNotReturn500()
    {
        using var res = await _rawHttp.PostAsync("api/v1/observations", content: null);
        Assert.True(
            res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.UnsupportedMediaType,
            $"Expected 401 or 415 on Content-Type-less POST /api/v1/observations, got {(int)res.StatusCode} ({res.StatusCode})");
    }

    public void Dispose()
    {
        _rawHttp.Dispose();
        _helper.Dispose();
    }
}
