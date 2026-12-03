using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.App.Services;

public interface IAuthService
{
    event Action? OnAuthStateChanged;

    AuthenticatedUserDto? CurrentUser { get; }
    bool HasInitialized { get; }
    bool IsAuthenticated { get; }
    bool IsGuestMode { get; }

    bool IsInRole(string role);
    Task InitializeAsync(CancellationToken ct = default);
    Task<(bool Success, string? Error)> LoginAsync(string email, string password, CancellationToken ct = default);
    Task<(bool Success, string? Error)> RegisterTrailUserAsync(string email, string displayName, string password, CancellationToken ct = default);
    Task<(bool Success, string? Error)> LoginDemoTrailUserAsync(CancellationToken ct = default);
    void EnterGuestMode();
    void ExitGuestMode();
    Task LogoutAsync();
}
