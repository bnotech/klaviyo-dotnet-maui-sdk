using Com.Bnotech.Klaviyo.Interop;

namespace Klaviyo.Maui;

internal sealed partial class PlatformKlaviyoInAppForms
{
    public void Register(int? seconds) => KlaviyoFormsBridge.Register(seconds is null, seconds.GetValueOrDefault());
    public void Unregister() => KlaviyoFormsBridge.Unregister();

    public void SetTokenProvider(Func<CancellationToken, Task<string>>? provider) =>
        KlaviyoFormsBridge.SetTokenProvider(provider is null ? null : new TokenProvider(provider));

    public void SetLifecycleHandler(Action<KlaviyoFormLifecycleEvent>? handler) =>
        KlaviyoFormsBridge.SetLifecycleHandler(handler is null ? null : new LifecycleHandler(handler));

    private sealed class TokenProvider(Func<CancellationToken, Task<string>> provider)
        : Java.Lang.Object, IFormsTokenProvider
    {
        public void Request(IFormsTokenCompletion completion) =>
            _ = CompleteTokenAsync(provider, CancellationToken.None, completion.Complete);
    }

    private sealed class LifecycleHandler(Action<KlaviyoFormLifecycleEvent> handler)
        : Java.Lang.Object, IFormsLifecycleHandler
    {
        public void OnEvent(int kind, string id, string name, string? buttonLabel, string? url) =>
            ForwardLifecycleEvent(handler, kind, id, name, buttonLabel, url);
    }
}
