using TrailTrkr.E2E.Infrastructure;
using TrailTrkr.E2E.Pages;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Tests;

[Trait("Category", "Mobile")]
public sealed class MapAndCustomRoutesTests(ITestOutputHelper output) : MobileTestBase(output)
{
    [Fact(DisplayName = "[TC-35][TC-37][TC-38][TC-67][FR-35][FR-37][FR-38] Renders Mapbox map and executes Custom Trail draw, edit, persistence, and delete")]
    public async Task TrailMap_CustomTrailCrud_Works()
    {
        var trailName = $"E2E Ridge {E2EConfig.UniqueSuffix()}";
        TrackCustomTrailPrefix(trailName);

        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var customTrail = new CustomTrailDetailPage(Dom);
        var saved = new SavedTrailsPage(Dom);
        var explore = new ExplorePage(Dom);

        await auth.EnsureAuthenticatedAsync();

        WebDomHelpers.MeasureForNfr(Output, "TC-67", "NFR-03", 5_000, () => map.WaitForMapReady());
        var legendText = Dom.WaitVisible(TrailMapPage.Legend).Text;
        Assert.Contains("Trails", legendText);
        Assert.Contains("Wildlife", legendText);
        Assert.Contains("Condition", legendText);

        Dom.Click(TrailMapPage.LocateBtn);
        map.StartDrawing();
        Assert.Contains("0 pts", Dom.WaitVisible(TrailMapPage.DrawProgress).Text);

        map.TapCanvasPoints((0.35, 0.42), (0.52, 0.48), (0.64, 0.58));
        Assert.Contains("3 pts", Dom.WaitVisible(TrailMapPage.DrawProgress).Text);

        Dom.Click(TrailMapPage.UndoBtn);
        Assert.Contains("2 pts", Dom.WaitVisible(TrailMapPage.DrawProgress).Text);

        Dom.Fill(TrailMapPage.TrailNameInput, trailName);
        Dom.SetCheckbox(TrailMapPage.ShareCheckbox, false);
        Dom.Click(TrailMapPage.SaveBtn);

        Assert.Contains(trailName, Dom.WaitVisible(TrailMapPage.NoticeBanner, TimeSpan.FromSeconds(20)).Text);
        Dom.Click(TrailMapPage.EditSavedLink);

        customTrail.WaitForVisible();
        Assert.Contains(trailName, Dom.WaitVisible(CustomTrailDetailPage.Root).Text);

        customTrail.OpenEditor();
        Dom.Fill(CustomTrailDetailPage.RegionInput, "West Lafayette Test Park");
        Dom.SelectOptionByValue(CustomTrailDetailPage.DifficultySelect, "Moderate");
        Dom.Fill(CustomTrailDetailPage.ElevationInput, "240");
        Dom.Fill(CustomTrailDetailPage.DurationInput, "35");
        Dom.Fill(CustomTrailDetailPage.DescriptionInput, "Automated E2E custom route along the ridge.");
        Dom.Fill(CustomTrailDetailPage.AddTagInput, "E2E-Verified");
        Dom.Click(CustomTrailDetailPage.AddTagBtn);
        Dom.Click(CustomTrailDetailPage.SaveBtn);

        Dom.WaitVisible(CustomTrailDetailPage.SaveNotice, TimeSpan.FromSeconds(15));
        var updatedText = Dom.WaitVisible(CustomTrailDetailPage.Root).Text;
        Assert.Contains("West Lafayette Test Park", updatedText);
        Assert.Contains("E2E-Verified", updatedText);

        nav.NavigateTo("saved");
        saved.WaitForVisible();
        Assert.Contains(trailName, Dom.WaitVisible(SavedTrailsPage.Root).Text);

        nav.NavigateTo("explore");
        explore.WaitForVisible();
        explore.Search(trailName);
        Assert.Contains(trailName, Dom.WaitVisible(ExplorePage.CustomCards).Text);

        Dom.Click(ExplorePage.CustomCards);
        customTrail.WaitForVisible();
        customTrail.OpenEditor();
        Dom.Click(CustomTrailDetailPage.DeleteBtn);
        map.WaitForScreenReady();

        nav.NavigateTo("saved");
        saved.WaitForVisible();
        Assert.DoesNotContain(trailName, Dom.WaitVisible(SavedTrailsPage.Root).Text);
    }
}
