# Build and upgrade the native integrations

## Toolchain and sources

Use the .NET SDK and workload set in `global.json` (`10.0.404`), with the MAUI packages from `Directory.Packages.props` (`10.0.110`). Restore `maui-ios` and/or `maui-android` as appropriate. For iOS use macOS and Xcode 27.2 (`27B52`); set `DEVELOPER_DIR` to select it if necessary. For Android install JDK 21, Android SDK Platform 36 and Build Tools 36.0.0, and set `ANDROID_HOME` or `ANDROID_SDK_ROOT`. The wrapper runs Gradle 8.14.3 via the committed, checksum-pinned Gradle wrapper.

The Swift bridge's deployment target is iOS 15.0 (the pinned Swift package declares iOS 13; the MAUI controls app keeps the stricter floor). Android's bridge and Klaviyo AARs target minSdk 23. The host can require a newer version; these package floors are not a device test matrix.

On CI, the portable `net10.0` tests run without the mobile workload resolver. The Android job provisions the SDK command-line tools and packages explicitly before installing the pinned .NET workload.

NuGet restore uses NuGet.org and, only for the isolated consumer check, the generated local Klaviyo feed. SwiftPM resolves the checked-in Xcode pin and lockfile using GitHub. Gradle uses Google Maven, Maven Central, the plugin portal, and JitPack (restricted to the Klaviyo group). The Android binding packages the pinned analytics, core and push-fcm AARs without generating bindings for them. The .NET Maven verifier cannot import Google's Firebase BOM through JitPack, so push-fcm's runtime dependencies are supplied explicitly. The native wrapper compiles against the pinned BOM's Firebase Messaging 23.4.0; the .NET runtime graph uses the available Xamarin.Firebase.Messaging 123.4.1 binding. On upgrades also inspect the merged service manifest and ensure the default leaves the host's FCM service in control.

## Validate packages before merging

```bash
dotnet test tests/Klaviyo.Maui.Core.Tests
python3 -m unittest discover -s eng/tests
python3 eng/verify-coverage.py
bash eng/test-swift-payload.sh
bash eng/test-swift-notification.sh
bash eng/verify-package.sh ios
bash eng/verify-package.sh ios-extension
bash eng/verify-package.sh android
```

The platform script packs the native binding, Core and MAUI packages into a **fresh local feed** and builds a copy of the consumer **outside the checkout** from only NuGet packages. Do not distribute or combine the single-platform facades these checks produce. Use the [release dry run](nuget-publishing.md) to build and verify the multi-target release facade and its exact-version dependencies.

The `ios-extension` check also packs the optional extension-only binding and verifies the host-built `.appex` for the simulator. Keep the default `ios` check extension-free. The extension target uses only `KlaviyoSwiftExtension` and is compiled with `APPLICATION_EXTENSION_API_ONLY=YES`.

For geofencing, check the iOS `KlaviyoLocation` product and diagnostic SPI, and the Android `location` and `location-core` runtime dependencies. The Android consumer check uses `apkanalyzer` to verify the final APK retains the native transition receiver and initializer without enabling boot restoration. See the [geofencing guide](../geofencing.md) for separate device and account verification.

Install the printed Release app on a disposable device/simulator and check cold start, initialization, identify and event. The UI confirms the managed/native call returned, not that the event was queued or delivered. Verify native enqueue and server delivery separately with an authorized Klaviyo test account. Do not store test IDs, profile data, or credentials in code or build logs. iOS device builds additionally need provisioning; the default script builds for a simulator.

## Upgrade one native platform at a time

1. Compare the new tagged SDK source, release notes, setup guides, manifests and dependency graph against the pinned revision. Review deployment floors, permission and lifecycle changes, and redistribution terms.
2. iOS: change the exact package revision in both `KlaviyoInterop.xcodeproj` and `KlaviyoNotificationServiceInterop.xcodeproj`, resolve packages, and review both `Package.resolved` files. Check the generated Objective-C headers, XCFramework slices and embedded resources. Update the Swift fallback's documented pin. Android: change `klaviyo` in `native/android/gradle/libs.versions.toml`; inspect `:bridge:dependencies` for compile/runtime, the JitPack POMs, and the resolved NuGet graph. Keep one provider of each shared AndroidX/Kotlin artifact.
3. Update the wrappers and bindings, inventory baseline and verifier together. Use `implemented` for mappings without full platform evidence; use `verified` only when the evidence covers the row's full behavior.
4. Re-run the local feed and Release launch/interaction checks on both platforms. `python3 eng/verify-coverage.py --require-verified` is the future parity gate; it intentionally fails while features remain incomplete.

## Rehearse .NET MAUI 11

Keep both native pins and lock inputs unchanged on a rehearsal branch. Install the supported .NET 11 SDK/workloads and the matching Xcode/Android toolchains. Update the SDK, MAUI packages and target frameworks, including the sample, tests and packaging script. Repeat all checks and compare the public API, package contents, minimum OS and app launch/interaction behavior against .NET 10. Keep .NET 10 as the supported baseline until that rehearsal passes.

Interop reference: [Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/maui/native-library-interop/) and the [CommunityToolkit sample](https://github.com/CommunityToolkit/Maui.NativeLibraryInterop/tree/main/template).
