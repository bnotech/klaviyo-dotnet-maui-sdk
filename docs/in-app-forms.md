# In-App Forms

In-App Forms are opt-in on iOS and Android. The native SDK decides whether, when, and how to display a published, targeted form. A successful registration call does not confirm that a form was downloaded, eligible, or shown.

## Prerequisites

- [Install](../README.md#installation) and [initialize](../README.md#initialization) Klaviyo in your MAUI app.
- Publish a mobile In-App Form in the Klaviyo account for your public Site ID. Confirm its audience, triggers, and display rules. On Android, use a supported, up-to-date System WebView (or Chrome where it provides WebView).
- For personalized forms, have an identified profile and an authenticated backend that can supply a token for that profile.

## Setup

### Enable forms

Call `UseKlaviyo()` in `MauiProgram` as usual. On Android this wires Klaviyo's application lifecycle before the first activity; do not register the same callbacks manually. On the UI thread, after `IKlaviyoClient.Initialize` succeeds and the app is ready to display forms, configure the app-wide `IKlaviyoInAppForms` singleton:

```csharp
forms.RegisterLifecycleHandler(formEvent =>
{
    // Observe KlaviyoFormShown, KlaviyoFormDismissed or KlaviyoFormCtaClicked.
    // The native SDK has already attempted CTA navigation.
});
forms.Register();
```

Omitting the timeout uses the native default (one hour of inactivity in the pinned releases). To override it, pass a `TimeSpan` of whole seconds from zero through `Int32.MaxValue`. Zero requests expiration as soon as the app is backgrounded; it does not disable expiration. Registering and unregistering forms on iOS schedules native work asynchronously.

The lifecycle handler runs on the UI thread. All events carry the form ID and name; only CTA events carry a button label and URL. CTA events are emitted only when a URL is configured, and the URL can be an external or system link. They are not a navigation success signal or an instruction to open the URL again. Dismissal reports a user-initiated action, not internal teardown. Replacing a handler or calling `UnregisterLifecycleHandler()` stops delivery to the old handler; a handler already running can finish. Remove a handler that captures a page when that page stops observing.

## Personalized forms

Personalization requires an identified Klaviyo profile and a token provider tied to the same signed-in app user. The app supplies the provider; this SDK does not implement a token endpoint, mint tokens, or ship signing material.

```csharp
client.IdentifyProfile(new() { ExternalId = authenticatedUserId });
forms.RegisterTokenProvider(cancellationToken =>
    authenticatedBackend.GetFreshKlaviyoTokenAsync(cancellationToken));
forms.Register();
```

Your provider should use your app's authenticated HTTPS session to obtain a fresh Klaviyo JWT on each call. The backend must enforce authorization, derive identity from the authenticated session (not an arbitrary client-supplied profile ID), and issue the Klaviyo token with the matching profile identifier and account configuration. Return only the token to the SDK; propagate acquisition failures and honor cancellation. Do not log tokens, profile data, or sensitive CTA URLs. The provider can run off the UI thread. Native Klaviyo owns token caching and refresh.

Let DNS and connection failures from `HttpClient` propagate as `HttpRequestException` so the native SDK can apply its reconnect policy. The bridge sends only a failure category, not the exception message or URL.

## Unregister and handle logout

Call `forms.Unregister()` on the UI thread to stop forms. The lifecycle handler and token provider are separate registrations; remove them explicitly when no longer needed.

At logout or before switching users, first call `forms.UnregisterTokenProvider()` on the UI thread, then `client.ResetProfile()` and change the app session. Identify the new profile and register a new provider only when its authenticated session is ready. This prevents a provider tied to the old session from being reused for the new user. Provider replacement/removal cancels requests at the MAUI layer; iOS also forwards native task cancellation. The pinned Android callback API cannot notify the host when it abandons an individual fetch; use a bounded timeout in your backend client. iOS applies provider changes asynchronously in call order; Android applies them synchronously.

## Verify and troubleshoot

### Verify on a test account

Run the Release sample on each platform with a disposable Klaviyo account, initialize, then select **Enable In-App Forms**. Trigger the form and observe shown, user-dismissed and URL CTA events; select **Disable In-App Forms** and confirm no further presentation.

If no form appears, check the Site ID, publication and targeting rules, trigger, and session settings. On older Android devices, check [Klaviyo's WebView compatibility notes](https://github.com/klaviyo/klaviyo-android-sdk/blob/4.6.0/README.md#webviews-compatibility).

The sample does not include an authenticated backend. Verify personalized targeting separately in your app with a disposable signed-in profile and backend, including logout and account switching. A Release consumer build proves packaging, not live form display, targeting, or personalization.
