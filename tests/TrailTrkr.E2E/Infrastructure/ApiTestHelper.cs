using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.E2E.Infrastructure;

public sealed record TestCredentials(
    string Email,
    string Password,
    string DisplayName,
    bool IsSeededDemo);

public sealed class ApiTestHelper : IDisposable
{
    private const string SeededDemoEmail = "explorer@trailtrkr.local";
    private const string SeededDemoPass = "TrailExplorer123!";
    private const string AutoRunnerEmail = "e2e.runner@trailtrkr.local";
    private const string AutoRunnerPass = "E2eTrailRunner123!";
    private const string AutoRunnerName = "E2E Runner";

    private static readonly SemaphoreSlim CredLock = new(1, 1);
    private static TestCredentials? _cachedCredentials;

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(20) };

    public TrailApiClient CreateClient()
    {
        var client = new TrailApiClient(_http);
        client.SetBaseUrl(E2EConfig.ApiBaseUrl);
        return client;
    }

    public async Task<TestCredentials> ResolveAutomatedCredentialsAsync(CancellationToken ct = default)
    {
        if (_cachedCredentials is not null)
            return _cachedCredentials;

        await CredLock.WaitAsync(ct);
        try
        {
            if (_cachedCredentials is not null)
                return _cachedCredentials;

            var api = CreateClient();

            if (!string.IsNullOrWhiteSpace(E2EConfig.OverrideEmail)
                && !string.IsNullOrWhiteSpace(E2EConfig.OverridePassword))
            {
                var auth = await api.LoginAsync(
                    new LoginRequest(E2EConfig.OverrideEmail, E2EConfig.OverridePassword), ct);
                _cachedCredentials = new TestCredentials(
                    auth.User.Email, E2EConfig.OverridePassword, auth.User.DisplayName,
                    string.Equals(auth.User.Email, SeededDemoEmail, StringComparison.OrdinalIgnoreCase));
                return _cachedCredentials;
            }

            try
            {
                var demo = await api.LoginAsync(new LoginRequest(SeededDemoEmail, SeededDemoPass), ct);
                _cachedCredentials = new TestCredentials(demo.User.Email, SeededDemoPass, demo.User.DisplayName, true);
                return _cachedCredentials;
            }
            catch
            {
                // Seeded demo account not active on target API; fall back to reusable E2E runner user.
            }

            try
            {
                var runner = await api.LoginAsync(new LoginRequest(AutoRunnerEmail, AutoRunnerPass), ct);
                _cachedCredentials = new TestCredentials(runner.User.Email, AutoRunnerPass, runner.User.DisplayName, false);
                return _cachedCredentials;
            }
            catch
            {
                var created = await api.RegisterAsync(
                    new RegisterRequest(AutoRunnerEmail, AutoRunnerName, AutoRunnerPass), ct);
                _cachedCredentials = new TestCredentials(created.User.Email, AutoRunnerPass, created.User.DisplayName, false);
                return _cachedCredentials;
            }
        }
        finally
        {
            CredLock.Release();
        }
    }

    public async Task<int> DeleteCustomTrailsByPrefixAsync(string prefix, CancellationToken ct = default)
    {
        var creds = await ResolveAutomatedCredentialsAsync(ct);
        var api = CreateClient();
        var auth = await api.LoginAsync(new LoginRequest(creds.Email, creds.Password), ct);
        api.SetBearerToken(auth.AccessToken);

        var trails = await api.GetCustomTrailsAsync(ct);
        var matches = trails.Where(t => t.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var trail in matches)
        {
            await api.DeleteCustomTrailAsync(trail.Id, ct);
        }
        return matches.Count;
    }

    public void Dispose() => _http.Dispose();
}
