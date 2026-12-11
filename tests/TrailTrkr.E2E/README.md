# TrailTrkr.E2E (Appium.WebDriver + xUnit)

.NET 10 / xUnit end-to-end testing project for **`TrailTrkr.App`** (via **`Appium.WebDriver` 9.1.0**) and **`TrailTrkr.Api`** (via `TrailApiClient`), aligned with the **CS 560 — TrailTrkr Testing Package** baseline test IDs (`TC-01`–`TC-70`, supplemental `TC-71`–`TC-77`) and Requirements Traceability Matrix (`FR-01`–`FR-64`, `NFR-01`–`NFR-06`).

## Why `Appium.WebDriver`

- **Native .NET / xUnit stack** matching `TrailTrkr.App` and `TrailTrkr.Shared` (`dotnet test`).
- **BlazorWebView Context Switching** (`SwitchToBlazorWebView`): locates elements via `[data-testid]` and sets Blazor `@bind` inputs + `<select>` controls directly in the DOM without slow software-keyboard toggling (`keyboard.hide()`).
- **Automatic OS permission handling** (`autoAcceptAlerts` on iOS, `autoGrantPermissions` on Android) and native GPS mocking (`driver.Location`).

## Test Suites & CS 560 Mapping

| Test Class | Category Trait | SDS Subsection / Test IDs | Linked Requirements |
| --- | --- | --- | --- |
| `Tests/ApiE2ETests.cs` | `Category=API` | `TC-01`, `TC-04`, `TC-06`–`TC-07`, `TC-15`, `TC-25`, `TC-41`, `TC-48`, `TC-65`, `TC-68`, `TC-73`, `TC-75`–`TC-77` | `FR-01`, `FR-04`, `FR-06`–`FR-07`, `FR-15`, `FR-25`, `FR-41`, `FR-48`, `FR-53`, `NFR-01`, `NFR-04` |
| `Tests/TrailDiscoveryTests.cs` | `Category=Mobile` | `3.2.1` (`TC-01`–`TC-05`, `TC-71`) | `FR-01`–`FR-05` |
| `Tests/TrailSafetyAndConditionsTests.cs` | `Category=Mobile` | `3.2.2` (`TC-06`–`TC-09`, `TC-12`, `TC-13`, `TC-72`) | `FR-06`–`FR-09`, `FR-12`, `FR-13` |
| `Tests/WildlifeObservationTests.cs` | `Category=Mobile` | `3.2.3` (`TC-14`–`TC-22`, `TC-25`, `TC-31`, `TC-33`, `TC-66`) | `FR-14`–`FR-33`, `NFR-02` |
| `Tests/MapAndCustomRoutesTests.cs` | `Category=Mobile` | `3.2.4` (`TC-35`, `TC-37`, `TC-38`, `TC-67`) | `FR-03`, `FR-35`, `FR-37`, `FR-38`, `NFR-03` |
| `Tests/AccountAndGuestTests.cs` | `Category=Mobile` | `3.2.6` (`TC-52`–`TC-54`, `TC-73`, `TC-74`) | `FR-52`–`FR-54` |
| `Tests/OptionalHikingAndPreferencesTests.cs` | `Category=Mobile` | `3.2.7` (`TC-59`, `TC-62`, `TC-70`) | `FR-59`, `FR-62`, `NFR-06` |

## Prerequisites (Appium 2.x / 3.x Server)

1. Install Appium and platform drivers:
   ```bash
   npm install -g appium
   appium driver install xcuitest       # iOS
   appium driver install uiautomator2   # Android
   ```
2. Boot an iOS Simulator (with Debug `TrailTrkr.App.app` installed) or Android Emulator/device (with Debug APK installed).
3. Start the Appium server in a separate terminal:
   ```bash
   # iOS:
   appium

   # Android (Appium 3.x driver-scoped flag):
   appium --allow-insecure=uiautomator2:chromedriver_autodownload
   ```

## Running Tests

### 1. API E2E Tests (No Appium / Simulator Required)
```bash
dotnet test tests/TrailTrkr.E2E/TrailTrkr.E2E.csproj --filter "Category=API" --logger "console;verbosity=detailed"
```

### 2. Mobile E2E Tests via `Appium.WebDriver` (iOS Simulator)
```bash
TRAILTRKR_PLATFORM=ios \
TRAILTRKR_DEVICE_NAME="iPhone 16" \
dotnet test tests/TrailTrkr.E2E/TrailTrkr.E2E.csproj --filter "Category=Mobile" --logger "console;verbosity=detailed"
```

### 3. Mobile E2E Tests via `Appium.WebDriver` (Android Emulator / Device)
```bash
TRAILTRKR_PLATFORM=android \
TRAILTRKR_DEVICE_NAME="Android Emulator" \
dotnet test tests/TrailTrkr.E2E/TrailTrkr.E2E.csproj --filter "Category=Mobile" --logger "console;verbosity=detailed"
```

## Environment Variables

- `TRAILTRKR_PLATFORM`: `ios` (default) or `android`
- `APPIUM_SERVER_URL`: Appium server URL (default: `http://127.0.0.1:4723/`)
- `TRAILTRKR_BUNDLE_ID`: Defaults to `com.companyname.trailtrkr.app`
- `TRAILTRKR_APP_PATH`: Optional `.app` / `.ipa` / `.apk` path to install automatically
- `TRAILTRKR_DEVICE_NAME` / `TRAILTRKR_UDID` / `TRAILTRKR_PLATFORM_VERSION`: Target device selector
- `TRAILTRKR_API_URL`: Defaults to `https://api.trailtrkr.rainbowwalleye.com`
- `TRAILTRKR_USER_EMAIL` / `TRAILTRKR_USER_PASSWORD`: Optional account override (falls back to `explorer@trailtrkr.local`, then `e2e.runner@trailtrkr.local`)
- `TRAILTRKR_RUN_REGISTRATION_TEST=1`: Opt-in flag to run `TC-52` account registration
