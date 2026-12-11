using TrailTrkr.E2E.Infrastructure;
using TrailTrkr.E2E.Pages;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Tests;

[Trait("Category", "Mobile")]
public sealed class OptionalHikingAndPreferencesTests(ITestOutputHelper output) : MobileTestBase(output)
{
    [Fact(DisplayName = "[TC-59][FR-59] Records catalog hike with turn-by-turn HUD, pause/resume, and saves to Profile")]
    public async Task HikeTracker_CatalogTrailWithSimulation_SavesToProfile()
    {
        var noteText = $"E2E Hike Note {E2EConfig.UniqueSuffix()}";

        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var hike = new HikeTrackerPage(Dom);
        var profile = new ProfilePage(Dom);

        await auth.EnsureAuthenticatedAsync();
        map.WaitForScreenReady();

        nav.NavigateTo("hike");
        hike.WaitForVisible();

        Dom.SelectFirstOptionWithPrefix(HikeTrackerPage.TrailSelect, "catalog:");
        Dom.Click(HikeTrackerPage.StartBtn);
        Dom.WaitVisible(HikeTrackerPage.PauseBtn, TimeSpan.FromSeconds(10));

        if (Dom.IsVisibleNow(HikeTrackerPage.TbtCard, TimeSpan.FromSeconds(3)))
        {
            Dom.Click(HikeTrackerPage.ToggleStepsBtn);
            if (Dom.IsVisibleNow(HikeTrackerPage.SimulateWalkBtn, TimeSpan.FromSeconds(2)))
            {
                Dom.Click(HikeTrackerPage.SimulateWalkBtn);
                Thread.Sleep(1_200);
                Dom.Click(HikeTrackerPage.SimulateWalkBtn);
            }
        }

        Dom.Click(HikeTrackerPage.PauseBtn);
        Dom.WaitVisible(HikeTrackerPage.ResumeBtn);
        Assert.Contains("PAUSED", Dom.WaitVisible(HikeTrackerPage.LiveHikePill).Text);

        Dom.Click(HikeTrackerPage.ResumeBtn);
        Dom.WaitVisible(HikeTrackerPage.PauseBtn);

        Dom.Fill(HikeTrackerPage.NotesInput, noteText);
        Dom.Click(HikeTrackerPage.FinishBtn);

        Assert.Contains("Hike Saved!", Dom.WaitVisible(HikeTrackerPage.SavedAlert, TimeSpan.FromSeconds(15)).Text);
        Dom.Click(HikeTrackerPage.ViewProfileBtn);

        profile.WaitForVisible();
        Assert.Contains(noteText, Dom.WaitVisible(ProfilePage.RecentHikes, TimeSpan.FromSeconds(15)).Text);
    }

    [Fact(DisplayName = "[TC-59][NFR-06] Records Free GPS Hike with simulated geolocation")]
    public async Task HikeTracker_FreeGpsHike_SavesSuccessfully()
    {
        var noteText = $"Free GPS E2E {E2EConfig.UniqueSuffix()}";

        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var hike = new HikeTrackerPage(Dom);

        await auth.EnsureAuthenticatedAsync();
        map.WaitForScreenReady();

        nav.NavigateTo("hike");
        hike.WaitForVisible();

        Dom.SelectOptionByValue(HikeTrackerPage.TrailSelect, "");
        Dom.Click(HikeTrackerPage.StartBtn);
        Dom.WaitVisible(HikeTrackerPage.FinishBtn);

        AppiumDriverFactory.TrySetGeolocation(
            Driver, E2EConfig.DefaultLatitude + 0.0005, E2EConfig.DefaultLongitude + 0.0005);

        Thread.Sleep(1_000);
        Dom.Fill(HikeTrackerPage.NotesInput, noteText);
        Dom.Click(HikeTrackerPage.FinishBtn);

        Assert.Contains("Free GPS Hike", Dom.WaitVisible(HikeTrackerPage.SavedAlert, TimeSpan.FromSeconds(15)).Text);
    }

    [Fact(DisplayName = "[TC-62][TC-70][FR-62][NFR-06] Toggles offline cache & metric units and tests live API connectivity")]
    public async Task ProfilePreferencesAndApiHealth_Work()
    {
        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var hike = new HikeTrackerPage(Dom);
        var profile = new ProfilePage(Dom);

        await auth.EnsureAuthenticatedAsync();
        map.WaitForScreenReady();

        nav.NavigateTo("profile");
        profile.WaitForVisible();

        Dom.SetCheckbox(ProfilePage.MetricUnitsCheckbox, true);
        Dom.SetCheckbox(ProfilePage.OfflineCacheCheckbox, true);

        nav.NavigateTo("hike");
        hike.WaitForVisible();
        var hikeText = Dom.WaitVisible(HikeTrackerPage.Root).Text;
        Assert.Contains("km", hikeText);
        Assert.Contains("meters", hikeText);

        nav.NavigateTo("profile");
        profile.WaitForVisible();
        Dom.SetCheckbox(ProfilePage.MetricUnitsCheckbox, false);

        Dom.Fill(ProfilePage.ApiUrlInput, E2EConfig.ApiBaseUrl);
        Dom.Click(ProfilePage.ApiTestBtn);
        Assert.Contains("Connected to", Dom.WaitVisible(ProfilePage.ApiStatus, TimeSpan.FromSeconds(15)).Text);
    }
}
