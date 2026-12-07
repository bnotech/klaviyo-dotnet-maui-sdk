# Klaviyo .NET MAUI SDK

## Documentation and GitHub communication

- Write all repository documentation in English, including new documents and edits to existing documents.
- Write all future pull request descriptions, pull request comments, and pull request reviews in English.

## Architecture

- This is an interop SDK for .NET MAUI 10 (iOS 15+, Android API 23+), pinned to Klaviyo Swift 5.6.0 and Android 4.6.0. It supports analytics, push notifications, deep links, and opt-in In-App Forms and geofencing.
- Apps reference only `Klaviyo.Maui`. `src/Klaviyo.Maui/Klaviyo.Maui.csproj` selects Core and the matching binding by target framework. `MauiAppBuilderExtensions.cs` registers a singleton `IKlaviyoClient` per DI container and wires Android lifecycle callbacks before the first activity. The app supplies the public Site ID separately through `Initialize`.
- Follow a call from `src/Klaviyo.Maui.Core/KlaviyoClient.cs` through `IPlatformKlaviyoBridge`, then `src/Klaviyo.Maui/Platforms/{iOS,Android}/PlatformKlaviyoBridge.cs`, then the binding and native `KlaviyoBridge.swift` or `KlaviyoBridge.kt`. Core targets plain `net10.0` so validation and payload contracts can be tested without mobile workloads; native SDKs own queueing, retries, and delivery.
- iOS builds `native/ios/KlaviyoInterop.xcodeproj` via the binding project; keep Swift Objective-C selectors and `src/Klaviyo.Maui.Binding.iOS/ApiDefinition.cs` in sync. Android builds `native/android/bridge` via Gradle and binds only the wrapper (`src/Klaviyo.Maui.Binding.Android/Transforms/Metadata.xml`). Upstream analytics/core/push-fcm AARs come from JitPack with `Bind="false"`; shared AndroidX/Kotlin dependencies come from NuGet to avoid duplicate classes. The Android binding declares push-fcm runtime dependencies explicitly (including `Xamarin.Firebase.Messaging`) because the Maven verifier cannot resolve Google's Firebase BOM through JitPack.
- `UseKlaviyo()` also registers singleton `IKlaviyoPush` (the token known to the native SDK) and `IKlaviyoDeepLinks`. Typed `KlaviyoIosPush` and `KlaviyoAndroidPush` hooks integrate with host callbacks; the app owns permission prompts, APNs/FCM setup, and navigation.
- `UseKlaviyo()` registers singleton `IKlaviyoInAppForms` without enabling forms. Configure it on the UI thread after initialization. The app supplies tokens from its authenticated backend and removes the provider before resetting a signed-in profile. The iOS framework must carry the SwiftPM forms resource bundle; Android packages the `forms` and `forms-core` AARs without binding their types.
- `UseKlaviyo()` registers singleton `IKlaviyoGeofencing` without enabling monitoring. The app owns opt-in, precise background permission, early launch and logout. The iOS-only diagnostic SPI requires an active registration request; iOS native authorization changes can restart monitoring after unregister. Android packages `location` and `location-core` without binding their types and disables the boot receiver. See `docs/geofencing.md`.
- Global exception handling and crash reporting are the host app's responsibility; the SDK contains and traces host callback exceptions instead of terminating the app. See `docs/host-app-responsibilities.md` for the pre-ship checklist.

## Interop contracts

- Keep rich payload changes aligned across `AnalyticsContracts.cs`, the source-generated `AnalyticsJson.cs`, and both native decoders. Use the existing typed property converter rather than reflection serialization or stringifying values. `AnalyticsTests.cs` asserts bridge calls and JSON using a recording fake.
- `IdentifyProfile` replaces the identifier set; `UpdateProfile` omits null named fields. Explicit null custom property values are distinct from omission: Android rejects top-level nulls, and iOS rejects incremental timezone changes (full profiles can include timezone). Preserve the capability checks in `KlaviyoClient.cs` so unsupported payloads fail before native dispatch.
- Keep initialization retryable after a bridge exception and idempotent for the same Site ID after success (`ClientTests.cs`). `ResetProfile` clears local identity; a native return is not proof of enqueue or server acceptance.
- Initialize before forwarding tokens. Keep manual forwarding and automatic tracking mutually exclusive for each callback; use one FCM service. The Android bridge manifest disables Firebase Messaging auto-init and the bundled Klaviyo service by default. See `docs/push-and-deep-links.md` and the sample's `AppDelegate.cs` / `MainApplication.cs` for ownership and iOS response completion rules.
- Resolve `IKlaviyoDeepLinks` before native callbacks and install `SetHandler` on the UI thread when navigation is ready. `PlatformKlaviyoDeepLinks` dispatches native destinations to `DeepLinkInbox`, which buffers up to 32. Only pass incoming HTTP(S) URLs on the app's configured tracking host to `TryHandleTrackingLink`; validate resolved destinations before navigation and never send them back to the resolver. See the iOS scene callbacks in sample `MauiProgram.cs` and Android intent handling in `MainApplication.cs`.
- When changing native coverage or pins, update the compatibility inventory in `docs/compatibility/` and its verifier alongside the wrappers. See `docs/maintainers/native-upgrades.md` for the SwiftPM/Xcode pin and lockfile, Android Gradle/MSBuild pin pair, and evidence required for `verified` rather than `implemented`.

## Build, test, and debug

- Run commands from the repo root. Use the SDK/workload set in `global.json` and MAUI packages in `Directory.Packages.props`. CI (`.github/workflows/build.yml`) uses macOS/Xcode 27.2 with `maui-ios`, and JDK 21 plus Android platform 36/build-tools 36.0.0 with `maui-android`.
- Portable checks (no mobile workloads): `MSBuildEnableWorkloadResolver=false dotnet test tests/Klaviyo.Maui.Core.Tests -c Release`, `python3 -m unittest discover -s eng/tests`, and `python3 eng/verify-coverage.py`.
- Release builds of `Klaviyo.Maui.Core` run the trim analyzer with `TrimmerSingleWarn=false` and treat IL2026, IL2046, and IL2075 as errors, keeping the no-reflection, source-generated JSON payload contract enforceable. Fix offending code at its root or annotate it deliberately; do not suppress these rules.
- On macOS, `bash eng/test-swift-payload.sh` compiles and tests `AnalyticsPayload.swift` without building the MAUI app.
- The iOS CI job also runs `bash eng/test-swift-notification.sh` to test the notification service extension's completion guard without APNs or signing.
- Run `bash eng/verify-package.sh ios` or `bash eng/verify-package.sh android` for a Release smoke build. Each packs a fresh local feed and restores a copied sample outside the checkout with an isolated NuGet cache. For IDE debugging, open `consumer/Klaviyo.Maui.Sample.csproj` under the printed **Package smoke workspace** and set `KlaviyoTargetFramework` to `net10.0-ios` or `net10.0-android`. The checkout sample cannot restore from NuGet.org alone.
- For runtime checks, launch that Release app with a disposable Klaviyo test account. Inspect native logs and verify server-side profile/event/consent state separately from the sample UI. On iOS, initialization installs a notification delegate proxy even without Klaviyo push configured; check callback forwarding if the host uses another provider.
- Use `klaviyomauisample://product/42` to test local routing without an account; real APNs/FCM delivery and OS link association require provisioned device tests. The default iOS smoke build does not embed an extension; `bash eng/verify-package.sh ios-extension` builds the opt-in C# extension via the host and checks the `.appex`. See `samples/Klaviyo.Maui.Sample.NotificationService/README.md` for signing and runtime checks, or `samples/iOSNotificationServiceExtension/README.md` for the separate Swift fallback.

## Release packaging

- Do not publish or combine the single-target smoke packages. `eng/pack-release.sh` stages Core, both platform bindings, the independent `Klaviyo.Maui.NotificationService.iOS` opt-in binding, and one dual-target facade with exact-version dependencies. Pass the staged feed and release tag to `eng/verify-package.sh` in `ios`, `ios-extension`, and `android` modes to test the same bytes intended for publishing.
- `.github/workflows/publish.yml` publishes staged artifacts to GitHub Packages in dependency order (facade last). Stable tags require `python3 eng/verify-coverage.py --require-verified`, which does not currently pass. See `docs/maintainers/nuget-publishing.md` for tag syntax, local dry runs, and partial-publish recovery.

## Agent skills

- GitHub Copilot CLI loads the Microsoft Learn MCP server from `.github/mcp.json` in trusted checkouts. Use `microsoft-learn` for official .NET MAUI and native binding documentation; no credentials are required.

- `.github/skills/` contains selected skills from [dotnet/skills at `399a0f3a8`](https://github.com/dotnet/skills/tree/399a0f3a87aef59b5ded28454fc600dfbdb533c9), including their bundled references, scripts, and upstream MIT license. Use this guide's pinned toolchain and repository commands when upstream examples differ. Use `migrate-dotnet10-to-dotnet11` only for the rehearsal described in `docs/maintainers/native-upgrades.md`.
