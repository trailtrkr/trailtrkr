namespace TrailTrkr.E2E.Infrastructure;

public static class E2EConfig
{
    public static string Platform =>
        (Environment.GetEnvironmentVariable("TRAILTRKR_PLATFORM") ?? "ios").Trim().ToLowerInvariant();

    public static Uri AppiumServerUri =>
        new(Environment.GetEnvironmentVariable("APPIUM_SERVER_URL") ?? "http://127.0.0.1:4723/");

    public static string BundleId =>
        Environment.GetEnvironmentVariable("TRAILTRKR_BUNDLE_ID") ?? "com.companyname.trailtrkr.app";

    public static string? AppPath =>
        Environment.GetEnvironmentVariable("TRAILTRKR_APP_PATH");

    public static string DeviceName =>
        Environment.GetEnvironmentVariable("TRAILTRKR_DEVICE_NAME")
        ?? (Platform == "android" ? "Android Emulator" : "iPhone");

    public static string? DeviceUdid =>
        Environment.GetEnvironmentVariable("TRAILTRKR_UDID");

    public static string? PlatformVersion =>
        Environment.GetEnvironmentVariable("TRAILTRKR_PLATFORM_VERSION");

    public static string ApiBaseUrl =>
        (Environment.GetEnvironmentVariable("TRAILTRKR_API_URL")
            ?? "https://api.trailtrkr.rainbowwalleye.com").TrimEnd('/');

    public static string? OverrideEmail =>
        Environment.GetEnvironmentVariable("TRAILTRKR_USER_EMAIL");

    public static string? OverridePassword =>
        Environment.GetEnvironmentVariable("TRAILTRKR_USER_PASSWORD");

    public static bool RunRegistrationTest =>
        Environment.GetEnvironmentVariable("TRAILTRKR_RUN_REGISTRATION_TEST") == "1";

    public const double DefaultLatitude = 40.4494;
    public const double DefaultLongitude = -86.9428;

    public static string UniqueSuffix() =>
        $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4]}";
}
