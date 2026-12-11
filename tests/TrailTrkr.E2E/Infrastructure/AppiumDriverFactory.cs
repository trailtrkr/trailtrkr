using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Enums;
using OpenQA.Selenium.Appium.iOS;

namespace TrailTrkr.E2E.Infrastructure;

public static class AppiumDriverFactory
{
    public static AppiumDriver CreateDriver(bool resetAppState = false)
    {
        var serverUri = E2EConfig.AppiumServerUri;
        var platform = E2EConfig.Platform;
        var commandTimeout = TimeSpan.FromSeconds(180);

        AppiumDriver driver = platform == "android"
            ? CreateAndroidDriver(serverUri, commandTimeout, resetAppState)
            : CreateIosDriver(serverUri, commandTimeout, resetAppState);

        driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromMilliseconds(500);
        return driver;
    }

    private static IOSDriver CreateIosDriver(Uri serverUri, TimeSpan commandTimeout, bool resetAppState)
    {
        var options = new AppiumOptions
        {
            PlatformName = "iOS",
            AutomationName = AutomationName.iOSXcuiTest,
            DeviceName = E2EConfig.DeviceName,
        };

        if (!string.IsNullOrWhiteSpace(E2EConfig.PlatformVersion))
            options.PlatformVersion = E2EConfig.PlatformVersion;

        if (!string.IsNullOrWhiteSpace(E2EConfig.DeviceUdid))
            options.AddAdditionalAppiumOption("udid", E2EConfig.DeviceUdid);

        if (!string.IsNullOrWhiteSpace(E2EConfig.AppPath))
            options.App = E2EConfig.AppPath;
        else
            options.AddAdditionalAppiumOption("bundleId", E2EConfig.BundleId);

        options.AddAdditionalAppiumOption("autoAcceptAlerts", true);
        options.AddAdditionalAppiumOption("includeSafariInWebviews", true);
        options.AddAdditionalAppiumOption("webviewConnectTimeout", 20000);
        options.AddAdditionalAppiumOption("noReset", !resetAppState);
        options.AddAdditionalAppiumOption("fullReset", false);

        return new IOSDriver(serverUri, options, commandTimeout);
    }

    private static AndroidDriver CreateAndroidDriver(Uri serverUri, TimeSpan commandTimeout, bool resetAppState)
    {
        var options = new AppiumOptions
        {
            PlatformName = "Android",
            AutomationName = AutomationName.AndroidUIAutomator2,
            DeviceName = E2EConfig.DeviceName,
        };

        if (!string.IsNullOrWhiteSpace(E2EConfig.PlatformVersion))
            options.PlatformVersion = E2EConfig.PlatformVersion;

        if (!string.IsNullOrWhiteSpace(E2EConfig.DeviceUdid))
            options.AddAdditionalAppiumOption("udid", E2EConfig.DeviceUdid);

        if (!string.IsNullOrWhiteSpace(E2EConfig.AppPath))
            options.App = E2EConfig.AppPath;

        options.AddAdditionalAppiumOption("appPackage", E2EConfig.BundleId);
        options.AddAdditionalAppiumOption("appActivity", "crc64*.MainActivity");
        options.AddAdditionalAppiumOption("appWaitActivity", "*");
        options.AddAdditionalAppiumOption("autoGrantPermissions", true);
        options.AddAdditionalAppiumOption("ensureWebviewsHavePages", true);
        options.AddAdditionalAppiumOption("chromedriverAutodownload", true);
        options.AddAdditionalAppiumOption("noReset", !resetAppState);

        return new AndroidDriver(serverUri, options, commandTimeout);
    }

    public static string SwitchToBlazorWebView(AppiumDriver driver, TimeSpan? timeout = null)
    {
        var limit = timeout ?? TimeSpan.FromSeconds(25);
        var deadline = DateTime.UtcNow + limit;

        while (DateTime.UtcNow < deadline)
        {
            var contexts = driver.Contexts;
            var webView = contexts.FirstOrDefault(c =>
                c.StartsWith("WEBVIEW", StringComparison.OrdinalIgnoreCase));
            if (webView is not null)
            {
                driver.Context = webView;
                return webView;
            }
            Thread.Sleep(400);
        }

        throw new TimeoutException(
            $"Timed out waiting for BlazorWebView context after {limit.TotalSeconds:0}s. Available contexts: [{string.Join(", ", driver.Contexts)}]");
    }

    public static void TrySetGeolocation(AppiumDriver driver, double latitude, double longitude)
    {
        try
        {
            var prev = driver.Context;
            if (!string.Equals(prev, "NATIVE_APP", StringComparison.OrdinalIgnoreCase))
                driver.Context = "NATIVE_APP";

            driver.Location = new Location
            {
                Latitude = latitude,
                Longitude = longitude,
                Altitude = 200
            };

            if (!string.IsNullOrEmpty(prev) && !string.Equals(prev, "NATIVE_APP", StringComparison.OrdinalIgnoreCase))
                driver.Context = prev;
        }
        catch
        {
            // Geolocation override is optional on physical devices lacking mock-location permissions.
        }
    }
}
