using OpenQA.Selenium.Appium;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Infrastructure;

/// <summary>
/// Base class for Appium.WebDriver mobile E2E test suites.
/// Opens an Appium session against TrailTrkr.App, switches to its BlazorWebView context,
/// mocks default geolocation, and cleans up created custom trails on disposal.
/// </summary>
public abstract class MobileTestBase : IAsyncLifetime
{
    private readonly bool _resetAppState;
    private readonly List<string> _trackedCustomTrailPrefixes = [];

    protected ITestOutputHelper Output { get; }
    protected ApiTestHelper ApiHelper { get; } = new();
    protected AppiumDriver Driver { get; private set; } = default!;
    protected WebDomHelpers Dom { get; private set; } = default!;

    protected MobileTestBase(ITestOutputHelper output, bool resetAppState = false)
    {
        Output = output;
        _resetAppState = resetAppState;
    }

    public Task InitializeAsync()
    {
        Driver = AppiumDriverFactory.CreateDriver(_resetAppState);
        try
        {
            Driver.TerminateApp(E2EConfig.BundleId);
            Driver.ActivateApp(E2EConfig.BundleId);
        }
        catch
        {
            // Ignore if driver does not support terminate/activate during initial launch.
        }
        AppiumDriverFactory.TrySetGeolocation(
            Driver, E2EConfig.DefaultLatitude, E2EConfig.DefaultLongitude);
        AppiumDriverFactory.SwitchToBlazorWebView(Driver);
        Dom = new WebDomHelpers(Driver);
        Dom.WaitVisible(OpenQA.Selenium.By.CssSelector(".mobile-shell"), TimeSpan.FromSeconds(25));
        return Task.CompletedTask;
    }

    protected void TrackCustomTrailPrefix(string prefix) =>
        _trackedCustomTrailPrefixes.Add(prefix);

    public async Task DisposeAsync()
    {
        foreach (var prefix in _trackedCustomTrailPrefixes)
        {
            try
            {
                await ApiHelper.DeleteCustomTrailsByPrefixAsync(prefix);
            }
            catch
            {
                // Best-effort cleanup.
            }
        }

        try
        {
            Driver?.TerminateApp(E2EConfig.BundleId);
        }
        catch
        {
            // Ignore app termination errors.
        }

        try
        {
            Driver?.Quit();
            Driver?.Dispose();
        }
        catch
        {
            // Ignore driver teardown errors.
        }

        ApiHelper.Dispose();
    }
}
