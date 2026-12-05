# Klaviyo for .NET MAUI

Integrates Klaviyo Swift 5.6.0 and Android 4.6.0 into .NET MAUI 10 apps. It supports profile identity and attributes, custom events, list subscription requests, [push notifications and deep links](docs/push-and-deep-links.md), and opt-in [In-App Forms](docs/in-app-forms.md) and [geofencing](docs/geofencing.md).

## Get started

1. Use .NET MAUI 10 and target iOS 15+ or Android API 23+. Add only `Klaviyo.Maui`; NuGet selects the matching binding and Core transitively. Use the [GitHub Packages feed or a local staged feed](docs/maintainers/nuget-publishing.md), with NuGet.org enabled for standard dependencies.
2. Register the client in `MauiProgram.CreateMauiApp()`:

   ```csharp
   using Klaviyo.Maui;

   builder.UseMauiApp<App>().UseKlaviyo();
   ```

3. Inject `IKlaviyoClient` and initialize when your public Site ID is available and your app is ready to track:

   ```csharp
   client.Initialize(siteId);
   client.IdentifyProfile(new() { Email = profileEmail, ExternalId = customerId });
   client.UpdateProfile(new() { FirstName = firstName });
   client.TrackEvent(new KlaviyoEvent("Completed onboarding")
   {
       UniqueId = onboardingId,
       Properties = new Dictionary<string, object?> { ["steps_completed"] = 3 }
   });
   // Only after collecting the appropriate consent:
   client.Subscribe(new KlaviyoSubscription(listId, new(Email: KlaviyoEmailConsent.Marketing)));
   // At logout:
   client.ResetProfile();
   ```

Use the **public** Site ID from a Klaviyo account, never a private API key. `UseKlaviyo()` registers one client per app DI container. Android also registers the native activity lifecycle callbacks during MAUI application creation, before the first activity. Registration does not supply a Site ID or request permissions. Do not separately initialize the native SDK when using this client.

Null, empty, and whitespace-only inputs are rejected before reaching native code. Calling `Initialize` again with the same Site ID is safe; a different ID after success, or identifying/tracking before success, throws. If the bridge throws during initialization, the caller can retry. A return from a native SDK call is not a server acknowledgement and does not expose errors logged internally by the native SDK.

`IdentifyProfile` submits the complete identifier set. Changing that set for an already identified user can replace native identity and clear omitted identifiers. `IdentifyEmail` is still available for incremental email identification. `UpdateProfile` forwards only supplied fields: a null named field means omit, not clear. `GetProfileIdentifiers` reads local SDK state, which may not reflect a just-submitted change. Use `ResetProfile` at logout to clear local identity, not to delete a server-side profile. An event before identification can create an anonymous history; the SDK links it when the user is identified. If your app must not create anonymous analytics profiles, defer both events and attribute-only profile updates until identification.

Property maps accept strings, booleans, integers within the signed 64-bit range, finite `float`/`double` values, arrays/lists, and nested `IReadOnlyDictionary<string, object?>` objects. Convert `decimal` values explicitly if floating-point precision is acceptable. Custom profile keys cannot use reserved native field names (such as `email` and `first_name`). For a top-level custom property, an omitted key is distinct from an explicit null: iOS can send JSON null; Android rejects that operation before dispatch. The pinned SDKs generate event timestamps and provide no public timestamp override. `UpdateProfile` supports setting location timezone on Android; on iOS it rejects a timezone patch because the native incremental key is absent. Supply timezone as part of the full profile on iOS.

Subscriptions apply to the currently tracked profile. Email requires an email address; SMS and WhatsApp require a phone number. Only request channels and consent types your user actually chose. `AllAvailableMarketing` deliberately requests the native broad marketing default, not an unsubscribe or consent-status query. Native code handles validation, queueing, retries and delivery. A returned call does not prove that the request was queued or accepted by Klaviyo.

Neither `UseKlaviyo` nor `Initialize` prompts for notification permission. Automatic callback forwarding is opt-in; see the [push guide](docs/push-and-deep-links.md) before enabling it in an app with its own delegates or messaging service.

Geofencing also requires an explicit opt-in, precise background location permission, and regions configured in your Klaviyo account. Follow the [geofencing guide](docs/geofencing.md) for platform setup, early launch and logout.

## Try the sample

Run `bash eng/verify-package.sh ios` or `bash eng/verify-package.sh android` to build the sample in Release from a temporary local NuGet feed. Use a disposable test account, profile and list. To check anonymous attribution, submit an event before identifying, identify and update the test profile, then reset and submit another event. Only request test-list consent with an address you control. Check native SDK logs separately from profile, event and consent state in Klaviyo. See the [native API inventory](docs/compatibility/klaviyo-5.6.0-android-4.6.0.json) for coverage.

To run the sample from an IDE, open `consumer/Klaviyo.Maui.Sample.csproj` under the printed **Package smoke workspace**. That copy already has a `NuGet.Config` pointing to the generated feed. Set `KlaviyoTargetFramework` to `net10.0-ios` or `net10.0-android` for the platform you built. If using a staged release feed, set `KlaviyoConsumerVersion` to its version without the `v`. The original sample in the checkout cannot restore from NuGet.org alone.
