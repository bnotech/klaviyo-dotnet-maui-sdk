namespace Klaviyo.Maui;

/// <summary>Opt-in control of the native In-App Forms integration.</summary>
/// <remarks>Call these methods on the UI thread after initializing <see cref="IKlaviyoClient"/>.</remarks>
public interface IKlaviyoInAppForms
{
    /// <summary>Enables forms using the native default or an explicit non-negative whole number of seconds.</summary>
    void Register(TimeSpan? sessionTimeout = null);

    /// <summary>Stops forms without removing the separately registered token provider or lifecycle handler.</summary>
    void Unregister();

    /// <summary>Replaces the provider. Return a fresh token from your authenticated backend for each request.</summary>
    /// <remarks>The provider can be invoked off the UI thread. Honor the supplied cancellation token.</remarks>
    void RegisterTokenProvider(Func<CancellationToken, Task<string>> provider);

    /// <summary>Removes the provider and cancels outstanding requests. Call before resetting a signed-in profile.</summary>
    void UnregisterTokenProvider();

    /// <summary>Replaces the handler observing native lifecycle events on the UI thread.</summary>
    void RegisterLifecycleHandler(Action<KlaviyoFormLifecycleEvent> handler);

    /// <summary>Removes the current lifecycle handler.</summary>
    void UnregisterLifecycleHandler();
}

public abstract record KlaviyoFormLifecycleEvent(string FormId, string FormName);

public sealed record KlaviyoFormShown(string FormId, string FormName)
    : KlaviyoFormLifecycleEvent(FormId, FormName);

public sealed record KlaviyoFormDismissed(string FormId, string FormName)
    : KlaviyoFormLifecycleEvent(FormId, FormName);

/// <summary>A CTA with a URL; the native SDK has already attempted navigation.</summary>
public sealed record KlaviyoFormCtaClicked(string FormId, string FormName, string ButtonLabel, string Url)
    : KlaviyoFormLifecycleEvent(FormId, FormName);
