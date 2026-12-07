# Klaviyo for .NET MAUI

A .NET MAUI integration for the native Klaviyo iOS and Android SDKs.

## Contents

- [Overview](#overview)
- [Requirements](#requirements)
- [Installation](#installation)
- [Initialization](#initialization)
- [Profile Identification](#profile-identification)
- [Event Tracking](#event-tracking)
- [Subscriptions](#subscriptions)
- [Push Notifications](#push-notifications)
- [Deep Linking](#deep-linking)
- [In-App Forms](#in-app-forms)
- [Geofencing](#geofencing)
- [Host App Responsibilities](#host-app-responsibilities)
- [Sample App](#sample-app)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)
- [License](#license)

## Overview

Use the MAUI SDK to identify profiles, update attributes, track custom events, and request list subscriptions. It also integrates push notifications, deep links, and opt-in In-App Forms and geofencing. The native SDKs own queueing, retries, and delivery; a call returning successfully does not confirm that Klaviyo received or accepted it.

This package wraps [Klaviyo Swift 5.6.0](https://github.com/klaviyo/klaviyo-swift-sdk/tree/5.6.0) and [Klaviyo Android 4.6.0](https://github.com/klaviyo/klaviyo-android-sdk/tree/4.6.0). See the [native API inventory](docs/compatibility/klaviyo-5.6.0-android-4.6.0.json) for what the MAUI integration exposes and what has been verified.

The library is trim-safe: payload serialization is source-generated and uses no reflection, and Release builds of the core library fail on trim analysis rules IL2026, IL2046, and IL2075.

## Requirements

- A .NET MAUI 10 app targeting iOS 15+ or Android API 23+.
- A Klaviyo account and its **public Site ID**. Never put a private API key in the app.

## Installation

Add a reference to `Klaviyo.Maui` only. NuGet selects Core and the matching native binding for each target; do not install a second copy of the native SDK.

Configure the project's GitHub Packages feed and keep NuGet.org enabled for other dependencies:

```shell
dotnet nuget add source https://nuget.pkg.github.com/bnotech/index.json --name klaviyo
```

For private packages, follow the [feed authentication instructions](docs/maintainers/nuget-publishing.md) and keep credentials out of source control. From your app project directory, replace `PACKAGE_VERSION` with a version available to you on that feed:

```shell
dotnet add package Klaviyo.Maui --version PACKAGE_VERSION
```

To try the integration without a published package, use the generated local feed described in [Sample App](#sample-app).

## Initialization

Register the SDK in `MauiProgram.CreateMauiApp()`:

```csharp
using Klaviyo.Maui;

builder.UseMauiApp<App>().UseKlaviyo();
```

`UseKlaviyo()` registers one `IKlaviyoClient` per app DI container and wires Android activity lifecycle callbacks before the first activity. It does not initialize Klaviyo or request permissions. Inject `IKlaviyoClient` (named `client` in these examples) and initialize it with the app's public Site ID before submitting SDK operations or forwarding push tokens:

```csharp
client.Initialize(siteId);
```

Do not initialize the native SDK separately. A blank Site ID is rejected. Repeating the same Site ID after success is safe; using a different one throws. If native initialization throws, the app can retry. Identify and track only after initialization succeeds.

## Profile Identification

Use values from your app's signed-in profile. Pass the complete set of identifiers to `IdentifyProfile`; changing the set can replace native identity and clear omitted identifiers. Use `IdentifyEmail` to set the email incrementally.

```csharp
client.IdentifyProfile(new() { Email = profileEmail, ExternalId = customerId });
client.UpdateProfile(new() { FirstName = firstName });
```

`UpdateProfile` sends only supplied named fields; a null named field is omitted, not cleared. Custom profile keys cannot use reserved native names such as `email` or `first_name`. On Android you can patch location timezone; on iOS you must include it in the full profile, because the incremental update rejects a timezone patch. `GetProfileIdentifiers()` reads local SDK state, which may not yet reflect a submitted change.

### Reset Profile

At logout, clear the SDK's local identity:

```csharp
client.ResetProfile();
```

This does not delete the server-side profile. If you enabled [personalized forms](docs/in-app-forms.md#personalized-forms) or [geofencing](docs/geofencing.md#3-unregister-and-handle-logout) for that profile, follow the relevant cleanup steps before resetting.

### Anonymous Tracking

Events sent before identification, including after a reset, can start an anonymous history that the SDK links when the user is identified. If your app must avoid creating anonymous analytics profiles, defer both events and attribute-only profile updates until you identify the user.

## Event Tracking

Use `TrackEvent("Completed onboarding")` for a named event, or pass `KlaviyoEvent` to attach properties and an optional unique ID:

```csharp
client.TrackEvent(new KlaviyoEvent("Completed onboarding")
{
    UniqueId = onboardingId,
    Properties = new Dictionary<string, object?> { ["steps_completed"] = 3 }
});
```

For a predefined metric, pass a `KlaviyoMetric` to the event constructor, for example `new KlaviyoEvent(KlaviyoMetric.ViewedProduct)`.

Event and profile property maps accept strings, booleans, integers within the signed 64-bit range, finite `float`/`double` values, arrays/lists, and nested `IReadOnlyDictionary<string, object?>` objects. Convert `decimal` explicitly if floating-point precision is acceptable. Omitting a custom property differs from explicitly setting it to null: iOS can send a top-level JSON null; Android rejects it before dispatch. The pinned SDKs set event timestamps; the MAUI API does not expose a timestamp override.

## Subscriptions

Request a subscription for the currently tracked profile only after collecting the user's consent for the requested channels and consent types. Email requires an email address; SMS and WhatsApp require a phone number. For example, after the user opts in to email marketing, pass your Klaviyo list ID:

```csharp
client.Subscribe(new KlaviyoSubscription(listId, new(Email: KlaviyoEmailConsent.Marketing)));
```

`KlaviyoSubscription.AllAvailableMarketing(listId)` requests the native SDK's broad marketing default. It is not an unsubscribe or consent-status query. Verify subscription and consent state in Klaviyo rather than treating a returned call as proof that the request was queued or accepted.

## Push Notifications

The app owns permission prompts, APNs/FCM setup, and any host notification policy. Choose manual or automatic forwarding for each callback; do not use both for the same delivery. See [Push Notifications setup](docs/push-and-deep-links.md#push-notifications) for iOS and Android. For rich iOS push, add the opt-in [C# notification service extension](samples/Klaviyo.Maui.Sample.NotificationService/README.md). The [Swift template](samples/iOSNotificationServiceExtension/README.md) is an alternative.

## Deep Linking

Resolve `IKlaviyoDeepLinks` before native callbacks and install the handler when navigation is ready. The host owns navigation, URL validation, and platform link association. See [Deep Linking setup](docs/push-and-deep-links.md#deep-linking) for app schemes and Klaviyo tracking links.

## In-App Forms

Forms are opt-in. Configure `IKlaviyoInAppForms` on the UI thread after initialization. For personalized forms, your authenticated backend supplies a token for the current profile. See the [In-App Forms guide](docs/in-app-forms.md) for setup, session settings, and logout.

## Geofencing

Geofencing requires explicit app opt-in, precise background location access, and regions configured in Klaviyo. See the [Geofencing guide](docs/geofencing.md) for platform permissions, early launch, and the limitations of unregistering on iOS.

## Host App Responsibilities

The SDK contains exceptions from host callbacks but does not install global exception handlers or report crashes; call failures such as an `Initialize` bridge exception still propagate to the caller. Install process-level handlers and a crash reporter in your app, and work through the [pre-ship checklist](docs/host-app-responsibilities.md) before releasing.

## Sample App

From the repository root, build a Release sample for your installed workload using a generated local NuGet feed:

```shell
bash eng/verify-package.sh ios
# Or, for Android:
bash eng/verify-package.sh android
```

For IDE use, open `consumer/Klaviyo.Maui.Sample.csproj` under the printed **Package smoke workspace**. That copy has a `NuGet.Config` pointing to the generated feed. Set `KlaviyoTargetFramework` to `net10.0-ios` or `net10.0-android` to match the build. If you supplied a staged release feed, set `KlaviyoConsumerVersion` to its package version without the `v`. The original checkout sample cannot restore from NuGet.org alone.

A successful build checks package integration, not live delivery. To verify analytics in the Release app, use a disposable Klaviyo test account, profile, and list. Submit an event before identifying, identify and update the profile, then reset and send another event. Use an address you control for test-list consent. Check native logs separately from profile, event, and consent state in Klaviyo.

## Troubleshooting

| Symptom | What to check |
|---|---|
| NuGet cannot find or restore `Klaviyo.Maui` | Check feed access and version availability, or use the generated sample workspace rather than the checkout project. |
| An operation throws before reaching Klaviyo | Check that initialization succeeded and that required IDs, identifiers, and names are not blank. Check the platform-specific property restrictions above. |
| A call returned but data is missing in Klaviyo | Check the Site ID, native logs, and the intended profile and account. A return is not a queue or delivery acknowledgement. |
| Push, links, forms, or geofencing do not work on a device | Check the corresponding guide's prerequisites and verification steps; a package build does not verify permissions, provider configuration, OS associations, or live delivery. |
| The app crashes and the report points at Klaviyo or a native callback | A crash is not always an unhandled exception the app owns: native faults or Swift traps can originate in the bridge or the upstream SDK. Symbolicate the managed and native frames and investigate the cause, and confirm the global handlers from [Host App Responsibilities](docs/host-app-responsibilities.md) are installed and the crash reporter is uploading. |

## Contributing

Read the [repository contribution guidance](AGENTS.md#documentation-and-github-communication), [native build and upgrade guide](docs/maintainers/native-upgrades.md), and [release packaging guide](docs/maintainers/nuget-publishing.md).

## License

This repository is licensed under the [MIT License](LICENSE).
