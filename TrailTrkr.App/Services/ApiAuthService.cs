using System.Text.Json;
using TrailTrkr.Shared.Api;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Services;

public sealed class ApiAuthService(TrailApiClient api) : IAuthService
{
    private const string TokenKey = "trailtrkr_auth_token";
    private const string ExpiresKey = "trailtrkr_auth_expires_utc";
    private const string UserKey = "trailtrkr_auth_user_json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;

    public event Action? OnAuthStateChanged;

    public AuthenticatedUserDto? CurrentUser { get; private set; }
    public bool HasInitialized => _initialized;
    public bool IsAuthenticated => CurrentUser is not null && api.HasBearerToken;
    public bool IsGuestMode { get; private set; }

    public bool IsInRole(string role) =>
        CurrentUser?.Roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)) == true;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (_initialized)
            return;

        await _initLock.WaitAsync(ct);
        try
        {
            if (_initialized)
                return;

            var token = await GetSecretAsync(TokenKey);
            var expiresRaw = await GetSecretAsync(ExpiresKey);
            var userJson = await GetSecretAsync(UserKey);

            if (string.IsNullOrWhiteSpace(token)
                || !DateTime.TryParse(expiresRaw, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expiresAt)
                || expiresAt <= DateTime.UtcNow.AddMinutes(1))
            {
                await ClearPersistedSessionAsync();
                _initialized = true;
                OnAuthStateChanged?.Invoke();
                return;
            }

            api.SetBearerToken(token);

            if (!string.IsNullOrWhiteSpace(userJson))
            {
                try
                {
                    CurrentUser = JsonSerializer.Deserialize<AuthenticatedUserDto>(userJson, JsonOptions);
                }
                catch
                {
                    CurrentUser = null;
                }
            }

            try
            {
                var remoteUser = await api.GetCurrentUserAsync(ct);
                if (remoteUser is not null)
                {
                    CurrentUser = remoteUser;
                    await SetSecretAsync(UserKey, JsonSerializer.Serialize(remoteUser, JsonOptions));
                }
                else
                {
                    await ClearPersistedSessionAsync();
                }
            }
            catch
            {
                // Server may be temporarily unreachable or URL changed; keep cached non-expired identity.
            }

            _initialized = true;
            OnAuthStateChanged?.Invoke();
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<(bool Success, string? Error)> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return (false, "Email and password are required.");

        try
        {
            var response = await api.LoginAsync(new LoginRequest(email.Trim(), password), ct);
            await PersistSessionAsync(response);
            return (true, null);
        }
        catch (TrailApiException ex)
        {
            return (false, ex.Message);
        }
        catch (Exception ex)
        {
            return (false, $"Could not sign in: {ex.Message}");
        }
    }

    public async Task<(bool Success, string? Error)> RegisterTrailUserAsync(
        string email,
        string displayName,
        string password,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(password))
            return (false, "Display name, email, and password are required.");

        try
        {
            var response = await api.RegisterAsync(
                new RegisterRequest(email.Trim(), displayName.Trim(), password),
                ct);
            await PersistSessionAsync(response);
            return (true, null);
        }
        catch (TrailApiException ex)
        {
            return (false, ex.Message);
        }
        catch (Exception ex)
        {
            return (false, $"Could not register account: {ex.Message}");
        }
    }

    public Task<(bool Success, string? Error)> LoginDemoTrailUserAsync(CancellationToken ct = default) =>
        LoginAsync("explorer@trailtrkr.local", "TrailExplorer123!", ct);

    public void EnterGuestMode()
    {
        IsGuestMode = true;
        OnAuthStateChanged?.Invoke();
    }

    public void ExitGuestMode()
    {
        if (!IsGuestMode) return;
        IsGuestMode = false;
        OnAuthStateChanged?.Invoke();
    }

    public async Task LogoutAsync()
    {
        IsGuestMode = false;
        await ClearPersistedSessionAsync();
        OnAuthStateChanged?.Invoke();
    }

    private async Task PersistSessionAsync(AuthTokenResponse response)
    {
        api.SetBearerToken(response.AccessToken);
        CurrentUser = response.User;
        IsGuestMode = false;
        _initialized = true;

        await SetSecretAsync(TokenKey, response.AccessToken);
        await SetSecretAsync(ExpiresKey, response.ExpiresAtUtc.ToString("O"));
        await SetSecretAsync(UserKey, JsonSerializer.Serialize(response.User, JsonOptions));

        OnAuthStateChanged?.Invoke();
    }

    private async Task ClearPersistedSessionAsync()
    {
        api.SetBearerToken(null);
        CurrentUser = null;

        RemoveSecret(TokenKey);
        RemoveSecret(ExpiresKey);
        RemoveSecret(UserKey);
        await Task.CompletedTask;
    }

    private static async Task<string?> GetSecretAsync(string key)
    {
        // Ensure legacy plaintext secrets from older builds are never retained in Preferences.
        Preferences.Default.Remove(key);

        try
        {
            var value = await SecureStorage.Default.GetAsync(key);
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
        catch
        {
            // SecureStorage unavailable (e.g., unsigned simulator/keychain): require fresh sign-in.
            return null;
        }
    }

    private static async Task SetSecretAsync(string key, string value)
    {
        Preferences.Default.Remove(key);

        try
        {
            await SecureStorage.Default.SetAsync(key, value);
        }
        catch
        {
            // Keep the token in memory for the current session only; never downgrade to Preferences.
        }
    }

    private static void RemoveSecret(string key)
    {
        try
        {
            SecureStorage.Default.Remove(key);
        }
        catch
        {
            // Ignore keychain errors on cleanup.
        }

        Preferences.Default.Remove(key);
    }
}
