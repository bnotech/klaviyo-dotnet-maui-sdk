namespace Klaviyo.Maui;

internal sealed class KlaviyoClient(IPlatformKlaviyoBridge bridge) : IKlaviyoClient
{
    private readonly object gate = new();
    private string? initializedSiteId;

    public void Initialize(string siteId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(siteId);
        lock (gate)
        {
            if (initializedSiteId == siteId)
                return;
            if (initializedSiteId is not null)
                throw new InvalidOperationException("Klaviyo is already initialized with a different Site ID.");

            bridge.Initialize(siteId);
            initializedSiteId = siteId;
        }
    }

    public void IdentifyEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        lock (gate)
        {
            EnsureInitialized();
            bridge.IdentifyEmail(email);
        }
    }

    public void TrackEvent(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (gate)
        {
            EnsureInitialized();
            bridge.TrackEvent(name);
        }
    }

    private void EnsureInitialized()
    {
        if (initializedSiteId is null)
            throw new InvalidOperationException("Initialize Klaviyo before identifying a profile or tracking an event.");
    }
}
