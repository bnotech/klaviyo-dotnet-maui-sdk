# In-App Forms

In-App Forms are opt-in on iOS and Android. The native SDK decides whether, when, and how to display a published, targeted form. A successful registration call does not confirm that a form was downloaded, eligible, or shown.

## Enable forms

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

Call `forms.Unregister()` to stop forms. The lifecycle handler and token provider are separate registrations; remove them explicitly when no longer needed.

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

At logout or before switching users, first call `forms.UnregisterTokenProvider()` on the UI thread, then `client.ResetProfile()` and change the app session. Identify the new profile and register a new provider only when its authenticated session is ready. This prevents a provider tied to the old session from being reused for the new user. Provider replacement/removal cancels requests at the MAUI layer; iOS also forwards native task cancellation. The pinned Android callback API cannot notify the host when it abandons an individual fetch; use a bounded timeout in your backend client. iOS applies provider changes asynchronously in call order; Android applies them synchronously.

## Verify on a test account

Publish a mobile In-App Form for the app's public Site ID in a disposable Klaviyo account, and configure its targeting, trigger, and display rules. Run the Release sample on each platform, initialize, then select **Enable In-App Forms**. Trigger the form and observe shown, user-dismissed and URL CTA events; select **Disable In-App Forms** and confirm no further presentation. Use supported, up-to-date Android System WebView (or Chrome where it provides WebView); check [Klaviyo's WebView compatibility notes](https://github.com/klaviyo/klaviyo-android-sdk/blob/4.6.0/README.md#webviews-compatibility) when testing older devices.

The sample does not include an authenticated backend. Verify personalized targeting separately in your app with a disposable signed-in profile and backend, including logout and account switching. A Release consumer build proves packaging, not live form display, targeting, or personalization.
