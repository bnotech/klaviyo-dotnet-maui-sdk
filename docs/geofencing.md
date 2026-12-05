# Geofencing

Klaviyo geofencing lets your app track when someone enters or exits regions configured in your Klaviyo account. The native Klaviyo SDK syncs the regions, registers them with the device, and creates transition events. Your app owns opt-in, permission prompts and the decision to stop tracking. `UseKlaviyo()` makes `IKlaviyoGeofencing` available through dependency injection; neither that call nor `Initialize()` enables location monitoring.

## Before you begin

- Set up [geofencing in Klaviyo](https://help.klaviyo.com/hc/en-us/articles/45194892526747) for the account associated with your **public Site ID**. Use a disposable test account and profile when verifying the integration.
- Install `Klaviyo.Maui` in a .NET MAUI 10 app targeting iOS 15+ or Android API 23+. The iOS package links `KlaviyoLocation` from Swift 5.6.0. The Android package includes Klaviyo 4.6.0 `location` and `location-core` plus their runtime dependencies. Do not install or initialize a second copy of the native SDK.
- Plan a user-facing flow that explains why you need precise location in the background. Obtaining OS permission is not the same as opting in to Klaviyo geofencing.

## 1. Configure location access

**iOS:** Add `NSLocationWhenInUseUsageDescription` and `NSLocationAlwaysAndWhenInUseUsageDescription` to your app's `Info.plist` with app-specific explanations. Also include `NSLocationAlwaysUsageDescription` if using .NET MAUI 10's `Permissions.LocationAlways`, which checks for the legacy key. Add `location` to `UIBackgroundModes` without replacing any existing modes. Ask for When In Use first and Always later from your foreground UI. Before registering, verify that Core Location reports `AuthorizedAlways` and `FullAccuracy`. If authorization is denied, downgraded, or approximate, do not request geofencing. Explain how the user can review their selection in Settings; do not prompt again at launch.

**Android:** Declare `ACCESS_COARSE_LOCATION` and `ACCESS_FINE_LOCATION` in the app manifest, plus `ACCESS_BACKGROUND_LOCATION` for Android 10 (API 29) and later. Klaviyo's Android AAR also contributes these declarations and `RECEIVE_BOOT_COMPLETED` during manifest merge. Review your **final merged manifest**, especially if the app does not use geofencing: remove inherited location permissions that your app does not otherwise need with higher-priority manifest merge rules. The SDK provider and transition receiver must remain present for apps using geofencing. Runtime permission and any required Google Play disclosures remain the host's responsibility.

Request foreground location first. Then, once precise location is granted, request background location separately on Android 10+ and direct the user to the app's location settings when the OS requires it. On Android 9 and earlier there is no separate background grant. Approximate or foreground-only permission does not activate geofencing on supported OS versions where background permission is separate. The [MAUI permissions guide](https://learn.microsoft.com/dotnet/maui/platform-integration/appmodel/permissions?view=net-maui-10.0) covers the permission APIs; check precise and background access separately where a single status does not distinguish them.

## 2. Register after opt-in

Inject `IKlaviyoClient` and `IKlaviyoGeofencing`. After explicit app opt-in and the required permissions, initialize with the public Site ID, then call `Register()`.

```csharp
client.Initialize(siteId);
geofencing.Register();
```

Save the app's opt-in separately from system permission, scoped to the correct account and, when appropriate, signed-in user. If the opt-in is already saved, restore it as early as possible at the next launch, after MAUI has built its services and Klaviyo has been initialized. On iOS, call from `MauiUIApplicationDelegate.FinishedLaunching`, not only from a page or scene callback; the app can be launched in the background for a location event. On Android, the sample calls from `MauiApplication.OnCreate` after `base.OnCreate()`. Do not run a permission prompt in these launch callbacks.

When the app regains focus or returns from Settings, recheck permission. If access is missing, stop or leave monitoring disabled. Your app should request registration again only if its opt-in still applies and all permissions are granted. Android's native SDK also observes permission changes while registered. On iOS, see the limitation below for what the native SDK can do independently of your app.

**Android reboot:** The binding disables the native boot receiver because Android Klaviyo 4.6.0 can restore cached regions even after an app has called `Unregister()`. No restoration is requested at boot. Register on the next app launch only if the app still has valid opt-in and the required permissions. Do not re-enable the upstream receiver. This does not disable ordinary transition delivery after the app registers.

## 3. Unregister and handle logout

When someone opts out or logs out of a profile that enabled geofencing, clear the saved opt-in first, then request `Unregister()` before resetting identity. `ResetProfile()` does not unregister geofencing. Avoid immediately toggling registration on and off: native operations are asynchronous, and a previously started sync or transition may still be in flight. The API has no completion signal for cleanup and cannot cancel events already queued or delivered. If the user wants to block location access at the OS level, explain how to revoke it in Settings.

**iOS 5.6.0 limitation:** After a registration, `Unregister()` requests removal of current regions but does not detach Klaviyo's Core Location delegate. If iOS restores Always authorization with full accuracy in the same process, the pinned SDK can start monitoring again without another `Register()` call or a retained app opt-in. The wrapper cannot prevent that restart through the native API. For a strict iOS opt-out, keep the app's location access revoked in Settings; don't rely on `Unregister()` alone. Before the first `Register()` in a process, the wrapper intentionally does not call native `Unregister()`, because that call would create the delegate and could start monitoring.

## iOS diagnostics only

Resolve `IKlaviyoIosGeofencingDiagnostics` on iOS and call `GetCurrentGeofencesAsync()` after `Register()` has returned and before calling `Unregister()`. Calls outside that window throw without touching the native location manager. The unordered snapshot contains the identifier, center latitude and longitude in degrees, and radius in meters for Klaviyo circular regions currently monitored by the OS. An empty snapshot is possible before sync completes or with no monitored regions. This uses a deprecated private Klaviyo SPI and is **not for production decisions**. Do not use it to infer consent, sync completion, or event delivery. There is no equivalent Android API in this integration.

## Verify and troubleshoot

Use the package-built sample's explicit permission and enable/disable controls. A returned call only confirms dispatch to the native SDK. Check local monitoring and logs separately from account event delivery. On a provisioned device with a test account, verify:

- Confirm that a fresh launch without opt-in never requests monitoring, and that denied/approximate permission blocks the app's registration request. After revocation, check what the OS reports. On iOS, regranting Always and precise authorization after a previous registration can restart native monitoring even if the app no longer opts in; test this separately.
- With a test region and opt-in, verify native monitoring and then confirm enter and exit events against the expected profile in Klaviyo. On iOS, also check a background launch and compare the diagnostic snapshot with the test region.
- On Android, reboot with permissions still granted, once after opting in and once after opting out with previously cached regions. There should be no boot restoration; subsequent launch only resumes the retained opt-in. Verify that logout does not restore opt-in on either platform.

A Release package-consumer build proves the binding can be linked and verifies the Android merged manifest, not that geofences were registered or events delivered. See the pinned [iOS setup guide](https://github.com/klaviyo/klaviyo-swift-sdk/blob/5.6.0/README.md#geofencing), [Android setup guide](https://github.com/klaviyo/klaviyo-android-sdk/blob/4.6.0/README.md#geofencing), and [Microsoft's Native Library Interop guidance](https://learn.microsoft.com/dotnet/communitytoolkit/maui/native-library-interop/).
