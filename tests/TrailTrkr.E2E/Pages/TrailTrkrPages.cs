using OpenQA.Selenium;
using TrailTrkr.E2E.Infrastructure;

namespace TrailTrkr.E2E.Pages;

public sealed class LoginGatePage(WebDomHelpers dom, ApiTestHelper apiHelper)
{
    public static readonly By Root = WebDomHelpers.ByTestId("login-gate-screen");
    public static readonly By SignInModeBtn = WebDomHelpers.ByTestId("auth-mode-signin");
    public static readonly By RegisterModeBtn = WebDomHelpers.ByTestId("auth-mode-register");
    public static readonly By DisplayNameInput = By.CssSelector("#gate-name-input");
    public static readonly By EmailInput = By.CssSelector("#gate-email-input");
    public static readonly By PasswordInput = By.CssSelector("#gate-password-input");
    public static readonly By SubmitBtn = WebDomHelpers.ByTestId("auth-submit-btn");
    public static readonly By DemoBtn = WebDomHelpers.ByTestId("auth-demo-btn");
    public static readonly By GuestBtn = WebDomHelpers.ByTestId("auth-guest-btn");
    public static readonly By ErrorBanner = WebDomHelpers.ByTestId("auth-error");
    public static readonly By ApiToggleBtn = WebDomHelpers.ByTestId("api-config-toggle");
    public static readonly By ApiUrlInput = By.CssSelector("#gate-api-url");
    public static readonly By ApiSaveBtn = WebDomHelpers.ByTestId("api-url-save-btn");
    public static readonly By ApiStatusBanner = WebDomHelpers.ByTestId("api-url-status");

    public void WaitForVisible() =>
        dom.WaitVisible(Root, TimeSpan.FromSeconds(20));

    public void EnsureSignedOut()
    {
        if (dom.IsVisibleNow(Root, TimeSpan.FromSeconds(2)))
            return;

        // Clear persisted Keychain/SecureStorage auth by signing out from Profile (or leaving Guest mode)
        // when the OS simulator retains session state across app launches.
        var nav = new RadialNavComponent(dom);
        nav.Open();

        var profileItem = RadialNavComponent.Item("profile");
        if (dom.IsVisibleNow(profileItem, TimeSpan.FromSeconds(2)))
        {
            dom.Click(profileItem);
            dom.WaitVisible(ProfilePage.Root, TimeSpan.FromSeconds(15));
            dom.Click(ProfilePage.SignOutBtn);
        }
        else
        {
            dom.Click(RadialNavComponent.Item("signin"));
        }

        WaitForVisible();
    }

    public void ConfigureApiUrl(string apiBaseUrl)
    {
        if (!dom.IsVisibleNow(ApiUrlInput, TimeSpan.FromMilliseconds(500)))
            dom.Click(ApiToggleBtn);

        dom.Fill(ApiUrlInput, apiBaseUrl);
        dom.Click(ApiSaveBtn);
        var status = dom.WaitVisible(ApiStatusBanner, TimeSpan.FromSeconds(15));
        Assert.Contains("Connected to", status.Text, StringComparison.OrdinalIgnoreCase);
    }

    public void SignIn(string email, string password)
    {
        dom.Click(SignInModeBtn);
        dom.Fill(EmailInput, email);
        dom.Fill(PasswordInput, password);
        dom.Click(SubmitBtn);
    }

    public void RegisterUser(string displayName, string email, string password)
    {
        dom.Click(RegisterModeBtn);
        dom.Fill(DisplayNameInput, displayName);
        dom.Fill(EmailInput, email);
        dom.Fill(PasswordInput, password);
        dom.Click(SubmitBtn);
    }

    public void ContinueAsGuest() => dom.Click(GuestBtn);

    public async Task EnsureAuthenticatedAsync()
    {
        if (!dom.IsVisibleNow(Root, TimeSpan.FromSeconds(2)))
            return;

        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TRAILTRKR_API_URL")))
            ConfigureApiUrl(E2EConfig.ApiBaseUrl);

        var creds = await apiHelper.ResolveAutomatedCredentialsAsync();
        if (creds.IsSeededDemo)
            dom.Click(DemoBtn);
        else
            SignIn(creds.Email, creds.Password);

        dom.WaitVisible(TrailMapPage.Root, TimeSpan.FromSeconds(25));
    }
}

public sealed class RadialNavComponent(WebDomHelpers dom)
{
    public static readonly By ToggleBtn = WebDomHelpers.ByTestId("radial-nav-toggle");
    public static By Item(string iconKey) => WebDomHelpers.ByTestId($"radial-nav-{iconKey}");

    public void Open()
    {
        var btn = dom.WaitVisible(ToggleBtn, TimeSpan.FromSeconds(10));
        if (!string.Equals(btn.GetAttribute("aria-expanded"), "true", StringComparison.OrdinalIgnoreCase))
        {
            dom.Click(ToggleBtn);
        }
    }

    public void NavigateTo(string iconKey)
    {
        Open();
        dom.Click(Item(iconKey));
    }
}

public sealed class TrailMapPage(WebDomHelpers dom)
{
    public static readonly By Root = WebDomHelpers.ByTestId("trail-map-screen");
    public static readonly By Canvas = WebDomHelpers.ByTestId("trail-map-canvas");
    public static readonly By Legend = WebDomHelpers.ByTestId("map-legend");
    public static readonly By LocateBtn = WebDomHelpers.ByTestId("map-locate-btn");
    public static readonly By DrawBtn = WebDomHelpers.ByTestId("map-draw-btn");
    public static readonly By SignInBtn = WebDomHelpers.ByTestId("map-signin-btn");
    public static readonly By DrawEditor = WebDomHelpers.ByTestId("trail-draw-editor");
    public static readonly By DrawProgress = WebDomHelpers.ByTestId("trail-draw-progress");
    public static readonly By TrailNameInput = By.CssSelector("#trail-name");
    public static readonly By ShareCheckbox = WebDomHelpers.ByTestId("trail-draw-share");
    public static readonly By UndoBtn = WebDomHelpers.ByTestId("trail-draw-undo");
    public static readonly By SaveBtn = WebDomHelpers.ByTestId("trail-draw-save");
    public static readonly By NoticeBanner = WebDomHelpers.ByTestId("trail-map-notice");
    public static readonly By EditSavedLink = WebDomHelpers.ByTestId("trail-map-edit-saved-link");

    public void WaitForScreenReady() =>
        dom.WaitVisible(LocateBtn, TimeSpan.FromSeconds(25));

    public void WaitForMapReady()
    {
        WaitForScreenReady();
        dom.WaitVisible(Legend, TimeSpan.FromSeconds(30));
    }

    public void StartDrawing()
    {
        dom.Click(DrawBtn);
        dom.WaitVisible(DrawEditor);
    }

    public void TapCanvasPoints(params (double fx, double fy)[] points)
    {
        foreach (var (fx, fy) in points)
        {
            dom.ClickMapCanvasAtFraction(Canvas, fx, fy);
            Thread.Sleep(200);
        }
    }
}

public sealed class ExplorePage(WebDomHelpers dom)
{
    public static readonly By Root = WebDomHelpers.ByTestId("explore-screen");
    public static readonly By HeroCta = WebDomHelpers.ByTestId("explore-hero-cta");
    public static readonly By SearchInput = WebDomHelpers.ByTestId("explore-search-input");
    public static readonly By ClearSearchBtn = WebDomHelpers.ByTestId("explore-search-clear");
    public static readonly By OfficialCards = WebDomHelpers.ByTestId("official-trail-card");
    public static readonly By CustomCards = WebDomHelpers.ByTestId("explore-custom-trail-card");
    public static readonly By ResetFiltersBtn = WebDomHelpers.ByTestId("explore-reset-filters-btn");
    public static By FilterChip(string key) => WebDomHelpers.ByTestId($"explore-filter-{key}");

    public void WaitForVisible() =>
        dom.WaitVisible(Root, TimeSpan.FromSeconds(15));

    public void Search(string query) =>
        dom.Fill(SearchInput, query);

    public string OpenFirstOfficialTrail()
    {
        var card = dom.WaitVisible(OfficialCards, TimeSpan.FromSeconds(15));
        var title = card.FindElement(By.CssSelector(".trail-card-title")).Text.Trim();
        dom.Click(OfficialCards);
        dom.WaitVisible(TrailDetailPage.Root, TimeSpan.FromSeconds(15));
        return title;
    }
}

public sealed class TrailDetailPage(WebDomHelpers dom)
{
    public static readonly By Root = WebDomHelpers.ByTestId("trail-detail-screen");
    public static readonly By SaveBtn = WebDomHelpers.ByTestId("trail-detail-save-btn");
    public static readonly By MapLink = WebDomHelpers.ByTestId("trail-detail-map-link");
    public static readonly By StartHikeBtn = WebDomHelpers.ByTestId("trail-detail-start-hike");
    public static readonly By SnapReportBtn = WebDomHelpers.ByTestId("trail-detail-snap-report");
    public static readonly By SafetyCard = WebDomHelpers.ByTestId("trail-safety-card");
    public static readonly By FeedPanel = WebDomHelpers.ByTestId("trail-feed-panel");
    public static readonly By FeedFilterAll = WebDomHelpers.ByTestId("feed-filter-all");
    public static readonly By FeedFilterProblems = WebDomHelpers.ByTestId("feed-filter-problems");
    public static readonly By FeedFilterWildlife = WebDomHelpers.ByTestId("feed-filter-wildlife");
    public static readonly By FeedFilterPhenomena = WebDomHelpers.ByTestId("feed-filter-phenomena");

    public void WaitForVisible() =>
        dom.WaitVisible(Root, TimeSpan.FromSeconds(15));
}

public sealed class CustomTrailDetailPage(WebDomHelpers dom)
{
    public static readonly By Root = WebDomHelpers.ByTestId("custom-trail-detail-screen");
    public static readonly By EditToggleBtn = WebDomHelpers.ByTestId("custom-trail-edit-toggle");
    public static readonly By NameInput = By.CssSelector("#ct-name");
    public static readonly By RegionInput = By.CssSelector("#ct-region");
    public static readonly By DifficultySelect = By.CssSelector("#ct-diff");
    public static readonly By ElevationInput = By.CssSelector("#ct-elev");
    public static readonly By DurationInput = By.CssSelector("#ct-dur");
    public static readonly By DescriptionInput = By.CssSelector("#ct-desc");
    public static readonly By AddTagInput = WebDomHelpers.ByTestId("custom-trail-add-tag-input");
    public static readonly By AddTagBtn = WebDomHelpers.ByTestId("custom-trail-add-tag-btn");
    public static readonly By ShareCheckbox = WebDomHelpers.ByTestId("custom-trail-share-checkbox");
    public static readonly By SaveBtn = WebDomHelpers.ByTestId("custom-trail-save-btn");
    public static readonly By DeleteBtn = WebDomHelpers.ByTestId("custom-trail-delete-btn");
    public static readonly By SaveNotice = WebDomHelpers.ByTestId("custom-trail-save-notice");

    public void WaitForVisible() =>
        dom.WaitVisible(Root, TimeSpan.FromSeconds(15));

    public void OpenEditor()
    {
        dom.Click(EditToggleBtn);
        dom.WaitVisible(NameInput);
    }
}

public sealed class HikeTrackerPage(WebDomHelpers dom)
{
    public static readonly By Root = WebDomHelpers.ByTestId("hike-tracker-screen");
    public static readonly By TrailSelect = WebDomHelpers.ByTestId("hike-trail-select");
    public static readonly By TbtCard = WebDomHelpers.ByTestId("hike-tbt-card");
    public static readonly By ToggleStepsBtn = WebDomHelpers.ByTestId("hike-toggle-steps-btn");
    public static readonly By SimulateWalkBtn = WebDomHelpers.ByTestId("hike-simulate-walk-btn");
    public static readonly By StartBtn = WebDomHelpers.ByTestId("hike-start-btn");
    public static readonly By PauseBtn = WebDomHelpers.ByTestId("hike-pause-btn");
    public static readonly By ResumeBtn = WebDomHelpers.ByTestId("hike-resume-btn");
    public static readonly By FinishBtn = WebDomHelpers.ByTestId("hike-finish-btn");
    public static readonly By NotesInput = By.CssSelector("#hike-notes");
    public static readonly By SavedAlert = WebDomHelpers.ByTestId("hike-saved-alert");
    public static readonly By ViewProfileBtn = WebDomHelpers.ByTestId("hike-view-profile-btn");
    public static readonly By LiveHikePill = WebDomHelpers.ByTestId("topbar-live-hike-pill");

    public void WaitForVisible() =>
        dom.WaitVisible(Root, TimeSpan.FromSeconds(15));
}

public sealed class RecordReportPage(WebDomHelpers dom)
{
    public static readonly By Root = WebDomHelpers.ByTestId("record-report-screen");
    public static readonly By WildlifeTab = WebDomHelpers.ByTestId("report-type-wildlife");
    public static readonly By ConditionTab = WebDomHelpers.ByTestId("report-type-condition");
    public static readonly By TrailSelect = WebDomHelpers.ByTestId("report-trail-select");
    public static readonly By SpeciesSearchInput = By.CssSelector("#species-search");
    public static readonly By SpeciesChip = WebDomHelpers.ByTestId("report-species-chip");
    public static readonly By TentativeSpeciesInput = By.CssSelector("#tentative-species");
    public static readonly By ObservationCountInput = By.CssSelector("#obs-count");
    public static readonly By ObservationVisibility = By.CssSelector("#obs-visibility");
    public static readonly By ObservationNotesInput = By.CssSelector("#obs-notes");
    public static readonly By ConditionChip = WebDomHelpers.ByTestId("report-condition-chip");
    public static readonly By ConditionDescriptionInput = By.CssSelector("#cond-desc");
    public static readonly By ConditionVisibility = By.CssSelector("#cond-visibility");
    public static readonly By AnonymousCheckbox = WebDomHelpers.ByTestId("report-anonymous-checkbox");
    public static readonly By ErrorBanner = WebDomHelpers.ByTestId("report-error");
    public static readonly By SubmitBtn = WebDomHelpers.ByTestId("report-submit-btn");
    public static readonly By SubmittedAlert = WebDomHelpers.ByTestId("report-submitted-alert");
    public static readonly By ViewFeedBtn = WebDomHelpers.ByTestId("report-view-feed-btn");

    public void WaitForVisible() =>
        dom.WaitVisible(Root, TimeSpan.FromSeconds(15));
}

public sealed class SavedTrailsPage(WebDomHelpers dom)
{
    public static readonly By Root = WebDomHelpers.ByTestId("saved-trails-screen");
    public static readonly By CustomRows = WebDomHelpers.ByTestId("saved-custom-trail-row");
    public static readonly By OfficialCards = WebDomHelpers.ByTestId("official-trail-card");

    public void WaitForVisible() =>
        dom.WaitVisible(Root, TimeSpan.FromSeconds(15));
}

public sealed class ProfilePage(WebDomHelpers dom)
{
    public static readonly By Root = WebDomHelpers.ByTestId("profile-screen");
    public static readonly By RecentHikes = WebDomHelpers.ByTestId("profile-recent-hikes");
    public static readonly By SignOutBtn = WebDomHelpers.ByTestId("profile-signout-btn");
    public static readonly By OfflineCacheCheckbox = WebDomHelpers.ByTestId("profile-offline-cache-checkbox");
    public static readonly By MetricUnitsCheckbox = WebDomHelpers.ByTestId("profile-metric-units-checkbox");
    public static readonly By ApiUrlInput = By.CssSelector("#api-url-input");
    public static readonly By ApiTestBtn = WebDomHelpers.ByTestId("profile-api-test-btn");
    public static readonly By ApiStatus = WebDomHelpers.ByTestId("profile-api-status");

    public void WaitForVisible() =>
        dom.WaitVisible(Root, TimeSpan.FromSeconds(15));
}
