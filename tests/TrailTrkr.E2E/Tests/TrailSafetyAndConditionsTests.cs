using TrailTrkr.E2E.Infrastructure;
using TrailTrkr.E2E.Pages;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Tests;

[Trait("Category", "Mobile")]
public sealed class TrailSafetyAndConditionsTests(ITestOutputHelper output) : MobileTestBase(output)
{
    [Fact(DisplayName = "[TC-06][TC-07][TC-13][FR-06][FR-07][FR-13] Displays safety assessment card and feed separation")]
    public async Task TrailDetail_SafetyAssessment_IsDisplayed()
    {
        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var explore = new ExplorePage(Dom);
        var detail = new TrailDetailPage(Dom);

        await auth.EnsureAuthenticatedAsync();
        map.WaitForScreenReady();

        nav.NavigateTo("explore");
        explore.WaitForVisible();
        explore.OpenFirstOfficialTrail();

        detail.WaitForVisible();
        var safetyCard = Dom.WaitVisible(TrailDetailPage.SafetyCard);
        Assert.Contains("Safety Assessment", safetyCard.Text);
        Assert.Contains("Park Admins", safetyCard.Text);
        Dom.WaitVisible(TrailDetailPage.FeedPanel);
    }

    [Fact(DisplayName = "[TC-08][TC-09][TC-12][TC-72][FR-08][FR-09][FR-12] Validates missing fields and submits private Trail Condition report")]
    public async Task TrailConditionReport_ValidatesAndSubmits_ToFeed()
    {
        var description = $"E2E downed branch hazard {E2EConfig.UniqueSuffix()}";

        var auth = new LoginGatePage(Dom, ApiHelper);
        var nav = new RadialNavComponent(Dom);
        var map = new TrailMapPage(Dom);
        var report = new RecordReportPage(Dom);
        var detail = new TrailDetailPage(Dom);

        await auth.EnsureAuthenticatedAsync();
        map.WaitForScreenReady();

        nav.NavigateTo("record");
        report.WaitForVisible();

        // TC-72: Missing trail & description triggers validation error
        Dom.Click(RecordReportPage.ConditionTab);
        Dom.Click(RecordReportPage.SubmitBtn);
        Dom.WaitVisible(RecordReportPage.ErrorBanner);

        // TC-08 / TC-09 / TC-12: Select trail, problem condition category, Private Log, and submit
        Dom.SelectFirstOptionWithPrefix(RecordReportPage.TrailSelect, "catalog:");
        Dom.SelectOptionByValue(RecordReportPage.ConditionVisibility, "Private");
        Dom.ClickMatchingText(
            RecordReportPage.ConditionChip,
            TimeSpan.FromSeconds(15),
            "Obstruction", "Flooding", "Erosion", "Surface Damage", "Infrastructure Damage");
        Dom.Fill(RecordReportPage.ConditionDescriptionInput, description);
        Dom.Click(RecordReportPage.SubmitBtn);

        var alert = Dom.WaitVisible(RecordReportPage.SubmittedAlert, TimeSpan.FromSeconds(20));
        Assert.Contains("Discovery Posted!", alert.Text);
        Assert.Contains("Unreviewed", alert.Text, StringComparison.OrdinalIgnoreCase);

        Dom.Click(RecordReportPage.ViewFeedBtn);
        detail.WaitForVisible();
        Dom.WaitVisible(TrailDetailPage.FeedPanel, TimeSpan.FromSeconds(15));
        Dom.Click(TrailDetailPage.FeedFilterProblems);
        Dom.WaitContainsText(TrailDetailPage.FeedPanel, description, TimeSpan.FromSeconds(15));
    }
}
