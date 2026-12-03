# Klaviyo .NET MAUI SDK

## Architecture

- This is an analytics-only interop SDK for .NET MAUI 10 (iOS 15+, Android API 23+), pinned to Klaviyo Swift 5.6.0 and Android 4.6.0. Push APIs, deep links, In-App Forms, and geofencing are out of scope.
- Apps reference only `Klaviyo.Maui`. `src/Klaviyo.Maui/Klaviyo.Maui.csproj` selects Core and the matching binding by target framework. `MauiAppBuilderExtensions.cs` registers a singleton `IKlaviyoClient` per DI container and wires Android lifecycle callbacks before the first activity. The app supplies the public Site ID separately through `Initialize`.
- Follow a call from `src/Klaviyo.Maui.Core/KlaviyoClient.cs` through `IPlatformKlaviyoBridge`, then `src/Klaviyo.Maui/Platforms/{iOS,Android}/PlatformKlaviyoBridge.cs`, then the binding and native `KlaviyoBridge.swift` or `KlaviyoBridge.kt`. Core targets plain `net10.0` so validation and payload contracts can be tested without mobile workloads; native SDKs own queueing, retries, and delivery.
- iOS builds `native/ios/KlaviyoInterop.xcodeproj` via the binding project; keep Swift Objective-C selectors and `src/Klaviyo.Maui.Binding.iOS/ApiDefinition.cs` in sync. Android builds `native/android/bridge` via Gradle and binds only the wrapper (`Transforms/Metadata.xml`). Upstream analytics/core AARs come from JitPack with `Bind="false"`; shared AndroidX/Kotlin dependencies come from NuGet to avoid duplicate classes.

## Interop contracts

- Keep rich payload changes aligned across `AnalyticsContracts.cs`, the source-generated `AnalyticsJson.cs`, and both native decoders. Use the existing typed property converter rather than reflection serialization or stringifying values. `AnalyticsTests.cs` asserts bridge calls and JSON using a recording fake.
- `IdentifyProfile` replaces the identifier set; `UpdateProfile` omits null named fields. Explicit null custom property values are distinct from omission: Android rejects top-level nulls, and iOS rejects incremental timezone changes (full profiles can include timezone). Preserve the capability checks in `KlaviyoClient.cs` so unsupported payloads fail before native dispatch.
- Keep initialization retryable after a bridge exception and idempotent for the same Site ID after success (`ClientTests.cs`). `ResetProfile` clears local identity; a native return is not proof of enqueue or server acceptance.
- When changing native coverage or pins, update the compatibility inventory in `docs/compatibility/` and its verifier alongside the wrappers. See `docs/maintainers/native-upgrades.md` for the SwiftPM/Xcode pin and lockfile, Android Gradle/MSBuild pin pair, and evidence required for `verified` rather than `implemented`.

## Build, test, and debug

- Run commands from the repo root. Use the SDK/workload set in `global.json` and MAUI packages in `Directory.Packages.props`. CI (`.github/workflows/build.yml`) uses macOS/Xcode 27.2 with `maui-ios`, and JDK 21 plus Android platform 36/build-tools 36.0.0 with `maui-android`.
- Portable checks (no mobile workloads): `MSBuildEnableWorkloadResolver=false dotnet test tests/Klaviyo.Maui.Core.Tests -c Release`, `python3 -m unittest discover -s eng/tests`, and `python3 eng/verify-coverage.py`.
- On macOS, `bash eng/test-swift-payload.sh` compiles and tests `AnalyticsPayload.swift` without building the MAUI app.
- Run `bash eng/verify-package.sh ios` or `bash eng/verify-package.sh android` for a Release smoke build. Each packs a fresh local feed and restores a copied sample outside the checkout with an isolated NuGet cache. For IDE debugging, open `consumer/Klaviyo.Maui.Sample.csproj` under the printed **Package smoke workspace** and set `KlaviyoTargetFramework` to `net10.0-ios` or `net10.0-android`. The checkout sample cannot restore from NuGet.org alone.
- For runtime checks, launch that Release app with a disposable Klaviyo test account. Inspect native logs and verify server-side profile/event/consent state separately from the sample UI. On iOS, initialization installs a notification delegate proxy even without Klaviyo push configured; check callback forwarding if the host uses another provider.

## Release packaging

- Do not publish or combine the single-target smoke packages. `eng/pack-release.sh` stages Core, both bindings, and one dual-target facade with exact-version dependencies. Pass the staged feed and release tag to `eng/verify-package.sh` for both platforms to test the same bytes intended for publishing.
- `.github/workflows/publish.yml` publishes staged artifacts to GitHub Packages in dependency order (facade last). Stable tags require `python3 eng/verify-coverage.py --require-verified`, which does not currently pass. See `docs/maintainers/nuget-publishing.md` for tag syntax, local dry runs, and partial-publish recovery.

## Agent skills

- GitHub Copilot CLI loads the Microsoft Learn MCP server from `.github/mcp.json` in trusted checkouts. Use `microsoft-learn` for official .NET MAUI and native binding documentation; no credentials are required.

- `.github/skills/` contains selected skills from [dotnet/skills at `399a0f3a8`](https://github.com/dotnet/skills/tree/399a0f3a87aef59b5ded28454fc600dfbdb533c9), including their bundled references, scripts, and upstream MIT license. Use this guide's pinned toolchain and repository commands when upstream examples differ. Use `migrate-dotnet10-to-dotnet11` only for the rehearsal described in `docs/maintainers/native-upgrades.md`.
