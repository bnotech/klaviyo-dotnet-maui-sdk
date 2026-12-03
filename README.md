# Klaviyo for .NET MAUI

This prerelease foundation integrates the Klaviyo Swift 5.6.0 and Android 4.6.0 analytics SDKs into .NET MAUI 10 apps. It supports initializing with a public Site ID, identifying a profile by email, and submitting named events. Push, In-App Forms, geofencing, and the rest of the profile and event APIs are not exposed yet. There is no public package feed for this milestone.

## Get started

1. Use .NET MAUI 10 and target iOS 15+ or Android API 23+. Follow the [build guide](docs/maintainers/native-upgrades.md) to create a local feed; add `Klaviyo.Maui` from that feed to the host app. Keep NuGet.org enabled for standard dependencies.
2. Register the client in `MauiProgram.CreateMauiApp()`:

   ```csharp
   using Klaviyo.Maui;

   builder.UseMauiApp<App>().UseKlaviyo();
   ```

3. Inject `IKlaviyoClient` and initialize when your public Site ID is available and your app is ready to track:

   ```csharp
   client.Initialize(siteId);
   client.IdentifyEmail(profileEmail);
   client.TrackEvent("Completed onboarding");
   ```

Use the **public** Site ID from a Klaviyo account, never a private API key. `UseKlaviyo()` registers one client per app DI container. Android also registers the native activity lifecycle callbacks during MAUI application creation, before the first activity. Registration does not supply a Site ID or request permissions. Do not separately initialize the native SDK when using this client.

Null, empty, and whitespace-only inputs are rejected before reaching native code. Calling `Initialize` again with the same Site ID is safe; a different ID after success, or identifying/tracking before success, throws. If the bridge throws during initialization, the caller can retry. A return from a native SDK call is not a server acknowledgement and does not expose errors logged internally by the native SDK.

On iOS, `Initialize()` runs the native SDK's automatic push bootstrap, which installs a `UNUserNotificationCenterDelegate` proxy even if you have not set up Klaviyo push. This does not prompt for notification permission. If your app uses its own delegate or another push provider, verify that notification callbacks still reach it after initialization.

## Try the sample

Run `bash eng/verify-package.sh ios` or `bash eng/verify-package.sh android` to build the sample in Release from a temporary local NuGet feed. Install the sample from the printed output directory, enter a Site ID for a test account, and use the explicit **Initialize**, **Identify test profile**, and **Submit test event** buttons. Use disposable test data. See the [native API inventory](docs/compatibility/klaviyo-5.6.0-android-4.6.0.json) for the planned platform integrations.

To run the sample from an IDE, open `consumer/Klaviyo.Maui.Sample.csproj` under the printed **Package smoke workspace**. That copy already has a `NuGet.Config` pointing to the generated feed. Add `KlaviyoTargetFramework=net10.0-ios` or `KlaviyoTargetFramework=net10.0-android` to the IDE's MSBuild properties for the platform you built, so it only restores that target. The original sample in the checkout cannot restore from NuGet.org alone.
