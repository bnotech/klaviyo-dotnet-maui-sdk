using Xunit;

namespace Klaviyo.Maui.Tests;

public class InAppFormsTests
{
    [Fact]
    public void RegistrationRequiresSuccessfulInitialization()
    {
        var (forms, bridge) = Create();
        bridge.Initialized = false;
        Assert.Throws<InvalidOperationException>(() => forms.Register());
        Assert.Throws<InvalidOperationException>(() => forms.Unregister());
        Assert.Throws<InvalidOperationException>(() => forms.RegisterTokenProvider(_ => Task.FromResult("token")));
        Assert.Throws<InvalidOperationException>(() => forms.RegisterLifecycleHandler(_ => { }));
        Assert.Empty(bridge.Timeouts);
        bridge.Initialized = true;
        forms.Register();
        forms.Unregister();
        Assert.True(bridge.Unregistered);
    }

    [Fact]
    public void UsesNativeDefaultAndValidatesExplicitTimeout()
    {
        var (forms, bridge) = Create();
        forms.Register();
        forms.Register(TimeSpan.Zero);
        forms.Register(TimeSpan.FromSeconds(42));
        Assert.Throws<ArgumentOutOfRangeException>(() => forms.Register(TimeSpan.FromTicks(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => forms.Register(TimeSpan.FromMilliseconds(500)));
        Assert.Throws<ArgumentOutOfRangeException>(() => forms.Register(TimeSpan.MaxValue));
        Assert.Equal(new int?[] { null, 0, 42 }, bridge.Timeouts);
    }

    [Fact]
    public async Task TokenRequestsPropagateSuccessFailureAndNativeCancellation()
    {
        var (forms, bridge) = Create();
        forms.RegisterTokenProvider(_ => Task.FromResult("token"));
        Assert.Equal(new FormsTokenResult("token", FormsTokenFailure.None), await Request(bridge.Provider!));
        forms.RegisterTokenProvider(_ => throw new InvalidOperationException());
        Assert.Equal(FormsTokenFailure.Unavailable, (await Request(bridge.Provider!)).Failure);
        forms.RegisterTokenProvider(_ => Task.FromResult(" "));
        Assert.Equal(FormsTokenFailure.Unavailable, (await Request(bridge.Provider!)).Failure);
        forms.RegisterTokenProvider(_ => throw new HttpRequestException(HttpRequestError.NameResolutionError, "private URL"));
        Assert.Equal(new FormsTokenResult(null, FormsTokenFailure.Connectivity), await Request(bridge.Provider!));
        forms.RegisterTokenProvider(_ => throw new HttpRequestException(HttpRequestError.SecureConnectionError, "private URL"));
        Assert.Equal(FormsTokenFailure.Unavailable, (await Request(bridge.Provider!)).Failure);

        using var cancellation = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        forms.RegisterTokenProvider(async token =>
        {
            started.SetResult();
            await Task.Delay(Timeout.Infinite, token);
            return "unreachable";
        });
        var request = Request(bridge.Provider!, cancellation.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellation.Cancel();
        Assert.Equal(FormsTokenFailure.Cancelled, (await request).Failure);
    }

    [Fact]
    public async Task ReplacedOrRemovedProviderCannotReturnAStaleToken()
    {
        var (forms, bridge) = Create();
        var result = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        forms.RegisterTokenProvider(_ => result.Task);
        var previous = bridge.Provider!;
        var pending = Request(previous);
        forms.RegisterTokenProvider(_ => Task.FromResult("fresh"));
        result.SetResult("stale");
        Assert.Equal(FormsTokenFailure.Cancelled, (await pending).Failure);
        Assert.Equal(FormsTokenFailure.Cancelled, (await Request(previous)).Failure);
        var current = bridge.Provider!;
        Assert.Equal("fresh", (await Request(current)).Token);
        forms.UnregisterTokenProvider();
        Assert.Null(bridge.Provider);
        Assert.Equal(FormsTokenFailure.Cancelled, (await Request(current)).Failure);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OldTokenCannotReachNativeWhileItsRegistrationIsBeingChanged(bool replace)
    {
        var (forms, bridge) = Create();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var result = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        forms.RegisterTokenProvider(_ =>
        {
            started.SetResult();
            return result.Task;
        });
        var pending = Request(bridge.Provider!);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        bridge.ChangingProvider = () =>
        {
            result.SetResult("stale");
            Assert.Equal(new FormsTokenResult(null, FormsTokenFailure.Cancelled),
                pending.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult());
        };
        if (replace)
            forms.RegisterTokenProvider(_ => Task.FromResult("fresh"));
        else
            forms.UnregisterTokenProvider();
    }

    [Fact]
    public void OnlyCurrentLifecycleHandlerReceivesEvents()
    {
        var (forms, bridge) = Create();
        var old = new List<KlaviyoFormLifecycleEvent>();
        var current = new List<KlaviyoFormLifecycleEvent>();
        forms.RegisterLifecycleHandler(old.Add);
        var previous = bridge.Handler!;
        forms.RegisterLifecycleHandler(current.Add);
        var shown = new KlaviyoFormShown("id", "name");
        var dismissed = new KlaviyoFormDismissed("id", "name");
        var cta = new KlaviyoFormCtaClicked("id", "name", "Shop", "https://example.com");
        previous(shown);
        var active = bridge.Handler!;
        active(shown);
        active(dismissed);
        active(cta);
        forms.UnregisterLifecycleHandler();
        Assert.Null(bridge.Handler);
        active(shown);
        Assert.Empty(old);
        Assert.Equal(new KlaviyoFormLifecycleEvent[] { shown, dismissed, cta }, current);
    }

    private static (KlaviyoInAppForms Forms, Bridge Bridge) Create()
    {
        var bridge = new Bridge();
        return (new KlaviyoInAppForms(bridge, () =>
        {
            if (!bridge.Initialized)
                throw new InvalidOperationException();
        }), bridge);
    }

    private static async Task<FormsTokenResult> Request(
        Func<CancellationToken, Action<FormsTokenResult>, Task> provider, CancellationToken cancellation = default)
    {
        var results = new List<FormsTokenResult>();
        await provider(cancellation, results.Add).WaitAsync(TimeSpan.FromSeconds(5));
        return Assert.Single(results);
    }

    private sealed class Bridge : IPlatformKlaviyoInAppForms
    {
        public bool Initialized { get; set; } = true;
        public bool Unregistered { get; private set; }
        public List<int?> Timeouts { get; } = [];
        public Func<CancellationToken, Action<FormsTokenResult>, Task>? Provider { get; private set; }
        public Action? ChangingProvider { get; set; }
        public Action<KlaviyoFormLifecycleEvent>? Handler { get; private set; }
        public void EnsureMainThread() { }
        public void Register(int? seconds) => Timeouts.Add(seconds);
        public void Unregister() => Unregistered = true;
        public void SetTokenProvider(Func<CancellationToken, Action<FormsTokenResult>, Task>? provider)
        {
            ChangingProvider?.Invoke();
            Provider = provider;
        }
        public void SetLifecycleHandler(Action<KlaviyoFormLifecycleEvent>? handler) => Handler = handler;
    }
}
