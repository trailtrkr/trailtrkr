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
}
