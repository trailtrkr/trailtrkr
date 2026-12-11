using TrailTrkr.E2E.Infrastructure;
using TrailTrkr.E2E.Pages;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Tests;

[Trait("Category", "Mobile")]
public sealed class WildlifeObservationTests(ITestOutputHelper output) : MobileTestBase(output)
{
    [Fact(DisplayName = "[TC-14..TC-22][TC-25][TC-31][TC-33][TC-66] Submits private Flora & Fauna observation and verifies feed visibility")]
    public async Task WildlifeObservation_SubmitsWithPrivateVisibility_AndAppearsInFeed()
    {
        var notes = $"E2E wildlife sighting {E2EConfig.UniqueSuffix()}";

        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var report = new RecordReportPage(Dom);
        var detail = new TrailDetailPage(Dom);

        await auth.EnsureAuthenticatedAsync();
        map.WaitForScreenReady();

        nav.NavigateTo("record");
        report.WaitForVisible();

        Dom.Click(RecordReportPage.WildlifeTab);
        Dom.SelectFirstOptionWithPrefix(RecordReportPage.TrailSelect, "catalog:");
        Dom.SelectOptionByValue(RecordReportPage.ObservationVisibility, "Private");

        Dom.Fill(RecordReportPage.SpeciesSearchInput, "deer");
        Thread.Sleep(500);
        if (domHasSpeciesChips(Driver))
        {
            Dom.Click(RecordReportPage.SpeciesChip);
        }
        else
        {
            Dom.Fill(RecordReportPage.TentativeSpeciesInput, "White-tailed deer (E2E)");
        }

        Dom.Fill(RecordReportPage.ObservationCountInput, "2");
        Dom.Fill(RecordReportPage.ObservationNotesInput, notes);
        Dom.SetCheckbox(RecordReportPage.AnonymousCheckbox, true);

        WebDomHelpers.MeasureForNfr(Output, "TC-66", "NFR-02", 5_000, () =>
        {
            Dom.Click(RecordReportPage.SubmitBtn);
            var alert = Dom.WaitVisible(RecordReportPage.SubmittedAlert, TimeSpan.FromSeconds(20));
            Assert.Contains("Discovery Posted!", alert.Text);
            Assert.Contains("Unreviewed", alert.Text, StringComparison.OrdinalIgnoreCase);
        });

        Dom.Click(RecordReportPage.ViewFeedBtn);
        detail.WaitForVisible();
        Dom.Click(TrailDetailPage.FeedFilterWildlife);
        var feedText = Dom.WaitVisible(TrailDetailPage.FeedPanel, TimeSpan.FromSeconds(15)).Text;
        Assert.Contains(notes, feedText);
        Assert.Contains("Anonymous Hiker", feedText);
    }

    private static bool domHasSpeciesChips(OpenQA.Selenium.Appium.AppiumDriver driver) =>
        driver.FindElements(RecordReportPage.SpeciesChip).Count > 0;
}
