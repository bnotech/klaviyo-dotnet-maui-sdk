using System.Diagnostics;

namespace Klaviyo.Maui;

internal interface IPlatformKlaviyoInAppForms
{
    void EnsureMainThread();
    void Register(int? seconds);
    void Unregister();
    void SetTokenProvider(Func<CancellationToken, Action<FormsTokenResult>, Task>? provider);
    void SetLifecycleHandler(Action<KlaviyoFormLifecycleEvent>? handler);
}

// These values are shared with KlaviyoFormsBridge.swift and KlaviyoFormsBridge.kt.
internal enum FormsTokenFailure
{
    None = 0,
    Unavailable = 1,
    Connectivity = 2,
    Cancelled = 3
}

internal readonly record struct FormsTokenResult(string? Token, FormsTokenFailure Failure);

internal sealed class KlaviyoInAppForms(IPlatformKlaviyoInAppForms bridge, Action ensureInitialized)
    : IKlaviyoInAppForms
{
    private readonly object tokenGate = new();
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
        ReplaceTokenLifetime(next);
        bridge.SetTokenProvider((cancellation, complete) => CompleteTokenAsync(provider, lifetime, cancellation, complete));
    }

    public void UnregisterTokenProvider()
    {
        EnsureReady();
        ReplaceTokenLifetime(null);
        bridge.SetTokenProvider(null);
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
        lock (tokenGate)
        {
            var previous = tokenLifetime;
            tokenLifetime = next;
            if (previous is not null)
                _ = CancelProviderAsync(previous);
        }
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

    private async Task CompleteTokenAsync(Func<CancellationToken, Task<string>> provider,
        CancellationToken lifetime, CancellationToken cancellation, Action<FormsTokenResult> complete)
    {
        FormsTokenResult result;
        try
        {
            result = new(await RequestTokenAsync(provider, lifetime, cancellation).ConfigureAwait(false), FormsTokenFailure.None);
        }
        catch (OperationCanceledException)
        {
            result = new(null, FormsTokenFailure.Cancelled);
        }
        catch (HttpRequestException error) when (error.HttpRequestError is
            HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError)
        {
            result = new(null, FormsTokenFailure.Connectivity);
        }
        catch (Exception)
        {
            Trace.TraceError("The Klaviyo token provider failed.");
            result = new(null, FormsTokenFailure.Unavailable);
        }
        // Swift applies provider changes asynchronously; serialize the actual native handoff with retirement.
        lock (tokenGate)
        {
            if (lifetime.IsCancellationRequested || cancellation.IsCancellationRequested)
                result = new(null, FormsTokenFailure.Cancelled);
            complete(result);
        }
    }
}
