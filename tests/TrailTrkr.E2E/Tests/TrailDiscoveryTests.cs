using TrailTrkr.E2E.Infrastructure;
using TrailTrkr.E2E.Pages;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Tests;

[Trait("Category", "Mobile")]
public sealed class TrailDiscoveryTests(ITestOutputHelper output) : MobileTestBase(output)
{
    [Fact(DisplayName = "[TC-01][TC-02][TC-71][FR-01][FR-02] Searches trails, filters by difficulty, and resets empty-match filters")]
    public async Task Explore_SearchFilterAndReset_Works()
    {
        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var explore = new ExplorePage(Dom);

        await auth.EnsureAuthenticatedAsync();
        map.WaitForScreenReady();

        nav.NavigateTo("explore");
        explore.WaitForVisible();

        var totalCards = Driver.FindElements(ExplorePage.OfficialCards).Count;
        Assert.True(totalCards > 0, "Expected at least one official trail card");

        Dom.Click(ExplorePage.FilterChip("moderate"));
        Dom.Click(ExplorePage.FilterChip("all"));
        Assert.Equal(totalCards, Driver.FindElements(ExplorePage.OfficialCards).Count);

        explore.Search("zzz-nonexistent-trail-999");
        Dom.WaitVisible(ExplorePage.ResetFiltersBtn);
        Dom.Click(ExplorePage.ResetFiltersBtn);
        Dom.WaitVisible(ExplorePage.OfficialCards);
        Assert.Equal(totalCards, Driver.FindElements(ExplorePage.OfficialCards).Count);
    }

    [Fact(DisplayName = "[TC-03][TC-04][TC-05][FR-03..FR-05] Inspects trail details, bookmarks in Saved Trails, and opens map link")]
    public async Task TrailDetail_MetadataBookmarksAndMapLink_Works()
    {
        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var explore = new ExplorePage(Dom);
        var detail = new TrailDetailPage(Dom);
        var saved = new SavedTrailsPage(Dom);

        await auth.EnsureAuthenticatedAsync();
        map.WaitForScreenReady();

        nav.NavigateTo("explore");
        explore.WaitForVisible();
        var trailTitle = explore.OpenFirstOfficialTrail();

        detail.WaitForVisible();
        var rootText = Dom.WaitVisible(TrailDetailPage.Root).Text;
        Assert.Contains(trailTitle, rootText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Distance", rootText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Elev. Gain", rootText, StringComparison.OrdinalIgnoreCase);

        var wasSaved = Dom.WaitVisible(TrailDetailPage.SaveBtn).Text.Contains("Saved", StringComparison.OrdinalIgnoreCase);
        Dom.Click(TrailDetailPage.SaveBtn);
        if (wasSaved)
        {
            Dom.WaitContainsText(TrailDetailPage.SaveBtn, "Save Trail");
            Dom.Click(TrailDetailPage.SaveBtn);
        }
        Dom.WaitContainsText(TrailDetailPage.SaveBtn, "Saved");

        nav.NavigateTo("saved");
        saved.WaitForVisible();
        Dom.WaitContainsText(SavedTrailsPage.Root, trailTitle, TimeSpan.FromSeconds(15));

        if (!wasSaved)
        {
            nav.NavigateTo("explore");
            explore.WaitForVisible();
            explore.Search(trailTitle);
            Dom.Click(ExplorePage.OfficialCards);
            detail.WaitForVisible();
            Dom.Click(TrailDetailPage.SaveBtn);
        }

        nav.NavigateTo("explore");
        explore.WaitForVisible();
        explore.OpenFirstOfficialTrail();
        Dom.Click(TrailDetailPage.MapLink);
        map.WaitForScreenReady();
    }
}
