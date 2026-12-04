using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
using TrailTrkr.Shared.Api;

namespace TrailTrkr.App.Services;

public sealed class ApiServerSettings(TrailApiClient api)
{
    private const string PreferenceKey = "trailtrkr_api_base_url";

    public string CurrentBaseUrl
    {
        get
        {
            var saved = Preferences.Default.Get(PreferenceKey, string.Empty);
            return string.IsNullOrWhiteSpace(saved) ? GetDefaultBaseUrl() : saved;
        }
    }

    public void ApplySavedUrl()
    {
        api.SetBaseUrl(CurrentBaseUrl);
    }

    public async Task<(bool Reachable, string Message)> SaveAndTestAsync(string url, CancellationToken ct = default)
    {
        try
        {
            api.SetBaseUrl(url);
            Preferences.Default.Set(PreferenceKey, api.BaseUrl);

            var ok = await api.CheckHealthAsync(ct);
            return ok
                ? (true, $"Connected to {api.BaseUrl}")
                : (false, $"Server at {api.BaseUrl} returned an error.");
        }
        catch (Exception ex)
        {
            return (false, $"Could not reach {api.BaseUrl}: {ex.Message}");
        }
    }

    public static string GetDefaultBaseUrl()
    {
        if (DeviceInfo.Platform == DevicePlatform.Android && DeviceInfo.DeviceType == DeviceType.Virtual)
            return "http://10.0.2.2:5024";

        return "http://localhost:5024";
    }
}
