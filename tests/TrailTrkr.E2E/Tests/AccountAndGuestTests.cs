using TrailTrkr.E2E.Infrastructure;
using TrailTrkr.E2E.Pages;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Tests;

[Trait("Category", "Mobile")]
public sealed class AccountAndGuestTests(ITestOutputHelper output)
    : MobileTestBase(output, resetAppState: true)
{
    [Fact(DisplayName = "[TC-73][TC-74][FR-53] Rejects invalid login credentials and enforces Guest read-only mode")]
    public void InvalidLoginAndGuestMode_WorkAsExpected()
    {
        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var explore = new ExplorePage(Dom);

        auth.EnsureSignedOut();
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TRAILTRKR_API_URL")))
            auth.ConfigureApiUrl(E2EConfig.ApiBaseUrl);

        auth.SignIn("nonexistent@trailtrkr.local", "WrongPassword99!");
        Dom.WaitVisible(LoginGatePage.ErrorBanner, TimeSpan.FromSeconds(15));

        auth.ContinueAsGuest();
        map.WaitForScreenReady();
        Dom.WaitVisible(TrailMapPage.SignInBtn);
        Dom.WaitHidden(TrailMapPage.DrawBtn);

        nav.Open();
        Dom.WaitVisible(RadialNavComponent.Item("map"));
        Dom.WaitVisible(RadialNavComponent.Item("explore"));
        Dom.WaitVisible(RadialNavComponent.Item("signin"));
        Dom.WaitHidden(RadialNavComponent.Item("record"));

        Dom.Click(RadialNavComponent.Item("explore"));
        explore.WaitForVisible();
        Assert.Contains("Sign In", Dom.WaitVisible(ExplorePage.HeroCta).Text);
        Dom.WaitVisible(ExplorePage.OfficialCards);

        Dom.Click(ExplorePage.HeroCta);
        auth.WaitForVisible();
    }

    [Fact(DisplayName = "[TC-53][TC-54][FR-53][FR-54] Authenticates TrailUser, verifies Profile identity & roles, and signs out")]
    public async Task TrailUserSignInAndSignOut_Works()
    {
        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var profile = new ProfilePage(Dom);

        auth.EnsureSignedOut();
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TRAILTRKR_API_URL")))
            auth.ConfigureApiUrl(E2EConfig.ApiBaseUrl);

        var creds = await ApiHelper.ResolveAutomatedCredentialsAsync();
        if (creds.IsSeededDemo)
            Dom.Click(LoginGatePage.DemoBtn);
        else
            auth.SignIn(creds.Email, creds.Password);

        map.WaitForScreenReady();
        Dom.WaitVisible(TrailMapPage.DrawBtn);

        nav.Open();
        foreach (var dest in new[] { "map", "explore", "hike", "record", "saved", "profile" })
            Dom.WaitVisible(RadialNavComponent.Item(dest));

        Dom.Click(RadialNavComponent.Item("profile"));
        profile.WaitForVisible();
        var profileText = Dom.WaitVisible(ProfilePage.Root).Text;
        Assert.Contains(creds.Email, profileText);
        Assert.Contains("TrailUser", profileText);

        Dom.Click(ProfilePage.SignOutBtn);
        auth.WaitForVisible();
    }

    [Fact(DisplayName = "[TC-52][FR-52] Registers a new TrailUser account (opt-in via TRAILTRKR_RUN_REGISTRATION_TEST=1)")]
    public void RegisterTrailUser_OptIn_Succeeds()
    {
        if (!E2EConfig.RunRegistrationTest)
        {
            Output.WriteLine("Skipped TC-52 per Section 4 shared-DB policy (set TRAILTRKR_RUN_REGISTRATION_TEST=1 to enable).");
            return;
        }

        var suffix = E2EConfig.UniqueSuffix();
        var email = $"e2e.hiker.{suffix}@trailtrkr.test";

        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var profile = new ProfilePage(Dom);

        auth.EnsureSignedOut();
        auth.RegisterUser($"E2E Hiker {suffix}", email, "TrailPass123!");
        map.WaitForScreenReady();

        nav.NavigateTo("profile");
        profile.WaitForVisible();
        var profileText = Dom.WaitVisible(ProfilePage.Root).Text;
        Assert.Contains(email, profileText);
        Assert.Contains("TrailUser", profileText);
    }
}
