using Xunit;

namespace Klaviyo.Maui.Tests;

public class GeofencingTests
{
    [Fact]
    public void ResolutionDoesNotOptIn()
    {
        var (_, _, bridge) = Create();
        Assert.Empty(bridge.Calls);
    }

    [Fact]
    public void GeofencingRequiresSuccessfulInitialization()
    {
        var (client, geofencing, bridge) = Create();
        Assert.Throws<InvalidOperationException>(geofencing.Register);
        bridge.FailInitialization = true;
        Assert.Throws<IOException>(() => client.Initialize("ABC123"));
        Assert.Throws<InvalidOperationException>(geofencing.Register);
        Assert.Throws<InvalidOperationException>(geofencing.Unregister);
        Assert.Empty(bridge.Calls);

        bridge.FailInitialization = false;
        client.Initialize("ABC123");
        geofencing.Register();
        geofencing.Unregister();
        Assert.Equal(["register", "unregister"], bridge.Calls);
    }

    [Fact]
    public void ExplicitOperationsPreserveOrder()
    {
        var (client, geofencing, bridge) = Create();
        client.Initialize("ABC123");
        geofencing.Register();
        geofencing.Unregister();
        geofencing.Register();
        Assert.Equal(["register", "unregister", "register"], bridge.Calls);
    }

    [Fact]
    public void BridgeFailurePropagatesAndCanBeRetried()
    {
        var (client, geofencing, bridge) = Create();
        client.Initialize("ABC123");
        var error = new IOException("Native registration failed.");
        bridge.RegisterError = error;
        Assert.Same(error, Assert.Throws<IOException>(geofencing.Register));
        bridge.RegisterError = null;
        geofencing.Register();
        Assert.Equal(["register", "register"], bridge.Calls);
    }

    [Fact]
    public void FailedIosRegistrationDoesNotEnableNativeUnregistration()
    {
        var (client, geofencing, bridge) = Create(stopRequiresPriorRegistration: true);
        client.Initialize("ABC123");
        bridge.RegisterError = new IOException("Native registration failed.");
        Assert.Throws<IOException>(geofencing.Register);
        geofencing.Unregister();
        Assert.Equal(["register"], bridge.Calls);
        bridge.RegisterError = null;
        geofencing.Register();
        geofencing.Unregister();
        Assert.Equal(["register", "register", "unregister"], bridge.Calls);
    }

    [Fact]
    public void DiagnosticsCannotDispatchBeforeOptInOrAfterUnregister()
    {
        var (client, geofencing, bridge) = Create();
        client.Initialize("ABC123");
        int Query() => geofencing.WithRegistration(() => { bridge.Calls.Add("query"); return 42; });
        Assert.Throws<InvalidOperationException>(() => Query());
        geofencing.Register();
        Assert.Equal(42, Query());
        geofencing.Unregister();
        Assert.Throws<InvalidOperationException>(() => Query());
        Assert.Equal(["register", "query", "unregister"], bridge.Calls);
    }

    [Fact]
    public void IosUnregisterDoesNotActivateAnUnusedNativeManager()
    {
        var (client, geofencing, bridge) = Create(stopRequiresPriorRegistration: true);
        client.Initialize("ABC123");
        geofencing.Unregister();
        Assert.Empty(bridge.Calls);
        geofencing.Register();
        geofencing.Unregister();
        Assert.Equal(["register", "unregister"], bridge.Calls);
    }

    [Fact]
    public void AndroidCanRequestCleanupWithoutRegisteringInTheCurrentProcess()
    {
        var (client, geofencing, bridge) = Create();
        client.Initialize("ABC123");
        geofencing.Unregister();
        Assert.Equal(["unregister"], bridge.Calls);
    }

    private static (KlaviyoClient, KlaviyoGeofencing, RecordingBridge) Create(bool stopRequiresPriorRegistration = false)
    {
        var bridge = new RecordingBridge();
        var client = new KlaviyoClient(bridge);
        return (client, new KlaviyoGeofencing(bridge, client.EnsureInitializedForGeofencing, stopRequiresPriorRegistration), bridge);
    }

    private sealed class RecordingBridge : IPlatformKlaviyoBridge, IPlatformKlaviyoGeofencing
    {
        public bool SupportsNullProperties => true;
        public bool SupportsIncrementalTimezone => true;
        public List<string> Calls { get; } = [];
        public bool FailInitialization { get; set; }
        public IOException? RegisterError { get; set; }

        public void Initialize(string siteId)
        {
            if (FailInitialization)
                throw new IOException("Native initialization failed.");
        }

        public void Register()
        {
            Calls.Add("register");
            if (RegisterError is { } error)
                throw error;
        }

        public void Unregister() => Calls.Add("unregister");
        public void IdentifyEmail(string email) => throw new NotSupportedException();
        public void TrackEvent(string name) => throw new NotSupportedException();
        public void IdentifyProfile(string json) => throw new NotSupportedException();
        public void UpdateProfile(string json) => throw new NotSupportedException();
        public void ResetProfile() => throw new NotSupportedException();
        public KlaviyoProfileIdentifiers GetProfileIdentifiers() => throw new NotSupportedException();
        public void TrackEventPayload(string json) => throw new NotSupportedException();
        public void Subscribe(string json) => throw new NotSupportedException();
    }
}
