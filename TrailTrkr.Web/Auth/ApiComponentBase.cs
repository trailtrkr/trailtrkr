using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TrailTrkr.Shared.Api;

namespace TrailTrkr.Web.Auth;

/// <summary>
/// Base class for portal pages that call TrailTrkr.Api as the signed-in user.
/// The user's session lives in the Blazor circuit, not in an HttpContext, so the
/// token is read from their claims each time a page asks for the client.
/// </summary>
public abstract class ApiComponentBase : ComponentBase
{
    [Inject]
    private TrailApiClient Api { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthState { get; set; } = default!;

    /// <summary>The API client, sending the signed-in user's access token.</summary>
    protected async Task<TrailApiClient> GetApiAsync()
    {
        var user = (await AuthState).User;
        Api.SetBearerToken(user.FindFirst(PortalAuthEndpoints.AccessTokenClaim)?.Value);
        return Api;
    }

    /// <summary>Why the last CallApiAsync failed, worded for the user; null if it succeeded.</summary>
    protected string? ApiError { get; private set; }

    /// <summary>
    /// Calls the API as the signed-in user. On failure it returns null and sets
    /// ApiError instead of throwing, so the page can show the message.
    /// </summary>
    protected async Task<T?> CallApiAsync<T>(Func<TrailApiClient, Task<T>> call) where T : class
    {
        ApiError = null;
        try
        {
            return await call(await GetApiAsync());
        }
        catch (TrailApiException ex)
        {
            ApiError = ex.Message;
        }
        catch (HttpRequestException)
        {
            ApiError = "Can't reach the TrailTrkr service right now. Try again shortly.";
        }
        return null;
    }

    /// <summary>Calls a void API endpoint as the signed-in user, returning false and setting ApiError on failure.</summary>
    protected async Task<bool> CallApiAsync(Func<TrailApiClient, Task> call)
    {
        ApiError = null;
        try
        {
            await call(await GetApiAsync());
            return true;
        }
        catch (TrailApiException ex)
        {
            ApiError = ex.Message;
        }
        catch (HttpRequestException)
        {
            ApiError = "Can't reach the TrailTrkr service right now. Try again shortly.";
        }
        return false;
    }
}
