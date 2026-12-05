namespace Klaviyo.Maui;

internal interface IPlatformKlaviyoGeofencing
{
    void Register();
    void Unregister();
}

internal sealed class KlaviyoGeofencing(IPlatformKlaviyoGeofencing bridge, Action ensureInitialized,
    bool stopRequiresPriorRegistration) : IKlaviyoGeofencing
{
    private readonly object gate = new();
    private bool hasRequestedRegistration;
    private bool registrationRequested;

    public void Register()
    {
        ensureInitialized();
        lock (gate)
        {
            hasRequestedRegistration = true;
            bridge.Register();
            registrationRequested = true;
        }
    }

    public void Unregister()
    {
        ensureInitialized();
        lock (gate)
        {
            registrationRequested = false;
            // On iOS, even unregister creates the native manager and installs its authorization delegate.
            if (!stopRequiresPriorRegistration || hasRequestedRegistration)
                bridge.Unregister();
        }
    }

    internal T WithRegistration<T>(Func<T> operation)
    {
        ensureInitialized();
        lock (gate)
        {
            if (!registrationRequested)
                throw new InvalidOperationException("Request Klaviyo geofencing registration before querying monitored regions.");
            return operation();
        }
    }
}
