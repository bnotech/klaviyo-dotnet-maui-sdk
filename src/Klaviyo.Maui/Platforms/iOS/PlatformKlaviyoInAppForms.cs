using Klaviyo.Maui.Binding.iOS;

namespace Klaviyo.Maui;

internal sealed partial class PlatformKlaviyoInAppForms
{
    public void Register(int? seconds) => NativeKlaviyoFormsBridge.Register(seconds is null, seconds.GetValueOrDefault());
    public void Unregister() => NativeKlaviyoFormsBridge.Unregister();

    public void SetTokenProvider(Func<CancellationToken, Action<FormsTokenResult>, Task>? provider) =>
        NativeKlaviyoFormsBridge.SetTokenProvider(provider is null ? null : request => _ = CompleteAsync(provider, request));

    public void SetLifecycleHandler(Action<KlaviyoFormLifecycleEvent>? handler) =>
        NativeKlaviyoFormsBridge.SetLifecycleHandler(handler is null ? null : (kind, id, name, label, url) =>
            ForwardLifecycleEvent(handler, kind, id, name, label, url));

    private static Task CompleteAsync(Func<CancellationToken, Action<FormsTokenResult>, Task> provider,
        NativeFormsTokenRequest request)
    {
        var cancellation = new CancellationTokenSource();
        request.SetCancellationHandler(() => _ = CancelAsync(cancellation));
        return provider(cancellation.Token, result => request.Complete(result.Token, (int)result.Failure));
    }

    private static async Task CancelAsync(CancellationTokenSource cancellation)
    {
        try
        {
            await cancellation.CancelAsync().ConfigureAwait(false);
        }
        catch (AggregateException)
        {
            System.Diagnostics.Trace.TraceError("A Klaviyo token cancellation callback failed.");
        }
    }
}
