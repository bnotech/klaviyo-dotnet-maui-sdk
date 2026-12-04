using System.Diagnostics;

namespace Klaviyo.Maui;

internal interface IPlatformKlaviyoInAppForms
{
    void EnsureMainThread();
    void Register(int? seconds);
    void Unregister();
    void SetTokenProvider(Func<CancellationToken, Task<string>>? provider);
    void SetLifecycleHandler(Action<KlaviyoFormLifecycleEvent>? handler);
}

internal sealed class KlaviyoInAppForms(IPlatformKlaviyoInAppForms bridge, Action ensureInitialized)
    : IKlaviyoInAppForms
{
    private CancellationTokenSource? tokenLifetime;
    private Action<KlaviyoFormLifecycleEvent>? lifecycleCallback;

    public void Register(TimeSpan? sessionTimeout = null)
    {
        EnsureReady();
        int? seconds = null;
        if (sessionTimeout is { } timeout)
        {
            long wholeSeconds = timeout.Ticks / TimeSpan.TicksPerSecond;
            if (timeout < TimeSpan.Zero || timeout.Ticks % TimeSpan.TicksPerSecond != 0 || wholeSeconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(sessionTimeout), "Use non-negative whole seconds up to Int32.MaxValue.");
            seconds = (int)wholeSeconds;
        }
        bridge.Register(seconds);
    }

    public void Unregister()
    {
        EnsureReady();
        bridge.Unregister();
    }

    public void RegisterTokenProvider(Func<CancellationToken, Task<string>> provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        EnsureReady();
        var next = new CancellationTokenSource();
        var lifetime = next.Token;
        bridge.SetTokenProvider(cancellation => RequestTokenAsync(provider, lifetime, cancellation));
        ReplaceTokenLifetime(next);
    }

    public void UnregisterTokenProvider()
    {
        EnsureReady();
        bridge.SetTokenProvider(null);
        ReplaceTokenLifetime(null);
    }

    public void RegisterLifecycleHandler(Action<KlaviyoFormLifecycleEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        EnsureReady();
        void Forward(KlaviyoFormLifecycleEvent formEvent)
        {
            if (lifecycleCallback != Forward)
                return;
            try
            {
                handler(formEvent);
            }
            catch (Exception)
            {
                Trace.TraceError("The Klaviyo form lifecycle handler failed.");
            }
        }
        bridge.SetLifecycleHandler(Forward);
        lifecycleCallback = Forward;
    }

    public void UnregisterLifecycleHandler()
    {
        EnsureReady();
        bridge.SetLifecycleHandler(null);
        lifecycleCallback = null;
    }

    private void EnsureReady()
    {
        bridge.EnsureMainThread();
        ensureInitialized();
    }

    private void ReplaceTokenLifetime(CancellationTokenSource? next)
    {
        var previous = tokenLifetime;
        tokenLifetime = next;
        if (previous is not null)
            _ = CancelProviderAsync(previous);
    }

    private static async Task CancelProviderAsync(CancellationTokenSource source)
    {
        try
        {
            await source.CancelAsync().ConfigureAwait(false);
        }
        catch (AggregateException)
        {
            Trace.TraceError("A Klaviyo token cancellation callback failed.");
        }
    }

    private static async Task<string> RequestTokenAsync(
        Func<CancellationToken, Task<string>> provider, CancellationToken lifetime, CancellationToken nativeCancellation)
    {
        lifetime.ThrowIfCancellationRequested();
        using var request = CancellationTokenSource.CreateLinkedTokenSource(lifetime, nativeCancellation);
        var cancellation = request.Token;
        cancellation.ThrowIfCancellationRequested();
        var result = await Task.Run(() => provider(cancellation), cancellation)
            .WaitAsync(cancellation).ConfigureAwait(false);
        lifetime.ThrowIfCancellationRequested();
        cancellation.ThrowIfCancellationRequested();
        return !string.IsNullOrWhiteSpace(result)
            ? result
            : throw new InvalidOperationException("The Klaviyo token provider returned an empty token.");
    }
}
