using System.Text.Json;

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

    public void IdentifyProfile(KlaviyoProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.Email is null && profile.PhoneNumber is null && profile.ExternalId is null)
            throw new ArgumentException("Identification needs at least one identifier.", nameof(profile));
        SubmitProfile(profile, bridge.IdentifyProfile);
    }

    public void UpdateProfile(KlaviyoProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        SubmitProfile(profile, json =>
        {
            if (profile.Location?.Timezone is not null && !bridge.SupportsIncrementalTimezone)
                throw new PlatformNotSupportedException("Set timezone in the complete profile on this platform.");
            bridge.UpdateProfile(json);
        });
    }

    public void ResetProfile() => Dispatch(bridge.ResetProfile);

    public KlaviyoProfileIdentifiers GetProfileIdentifiers()
    {
        lock (gate)
        {
            EnsureInitialized();
            return bridge.GetProfileIdentifiers();
        }
    }

    public void TrackEvent(KlaviyoEvent analyticsEvent)
    {
        ArgumentNullException.ThrowIfNull(analyticsEvent);
        if (analyticsEvent.Properties?.Keys.Any(k => k is "$event_id" or "$value" or "$value_currency" or "_time") == true)
            throw new ArgumentException("Use the typed event fields instead of reserved native property keys.", nameof(analyticsEvent));
        if (analyticsEvent.Value is { } value && !double.IsFinite(value))
            throw new ArgumentException("Event values must be finite numbers.", nameof(analyticsEvent));
        Dispatch(() =>
        {
            EnsureSupportedProperties(analyticsEvent.Properties);
            bridge.TrackEventPayload(JsonSerializer.Serialize(analyticsEvent, AnalyticsJson.Default.KlaviyoEvent));
        });
    }

    public void Subscribe(KlaviyoSubscription subscription)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        ArgumentException.ThrowIfNullOrWhiteSpace(subscription.ListId);
        if (subscription.Channels is { } channels)
        {
            int?[] flags = [(int?)channels.Email, (int?)channels.Sms, (int?)channels.Whatsapp];
            if (flags.All(flag => flag is null) || flags.Any(flag => flag is < 1 or > 3))
                throw new ArgumentException("Request at least one channel and only its supported consent flags.", nameof(subscription));
        }

        Dispatch(() => bridge.Subscribe(JsonSerializer.Serialize(subscription, AnalyticsJson.Default.KlaviyoSubscription)));
    }

    private void SubmitProfile(KlaviyoProfile profile, Action<string> submit)
    {
        foreach (var identifier in new[] { profile.Email, profile.PhoneNumber, profile.ExternalId })
            if (identifier is not null)
                ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        if (profile.Location is { } location &&
            (location.Latitude is { } latitude && !double.IsFinite(latitude)
                || location.Longitude is { } longitude && !double.IsFinite(longitude)))
            throw new ArgumentException("Profile coordinates must be finite numbers.", nameof(profile));
        if (profile.Properties?.Keys.Any(k => k is
            "email" or "phone_number" or "external_id" or "anonymous_id" or "push_token" or
            "first_name" or "last_name" or "organization" or "title" or "image" or "address1" or "address2" or
            "city" or "country" or "latitude" or "longitude" or "region" or "zip" or "timezone") == true)
            throw new ArgumentException("Custom profile properties cannot use reserved native field names.", nameof(profile));
        Dispatch(() =>
        {
            EnsureSupportedProperties(profile.Properties);
            submit(JsonSerializer.Serialize(profile, AnalyticsJson.Default.KlaviyoProfile));
        });
    }

    private void EnsureSupportedProperties(IReadOnlyDictionary<string, object?>? properties)
    {
        if (!bridge.SupportsNullProperties && properties?.Values.Any(value => value is null) == true)
            throw new PlatformNotSupportedException("The native SDK does not support null top-level properties on this platform.");
    }

    private void Dispatch(Action operation)
    {
        lock (gate)
        {
            EnsureInitialized();
            operation();
        }
        }

        internal void EnsureInitializedForForms()
        {
            lock (gate)
            {
                if (initializedSiteId is null)
                    throw new InvalidOperationException("Initialize Klaviyo before configuring In-App Forms.");
            }
    }

    internal void EnsureInitializedForGeofencing()
    {
        lock (gate)
        {
            if (initializedSiteId is null)
                throw new InvalidOperationException("Initialize Klaviyo before using geofencing.");
        }
    }

    private void EnsureInitialized()
    {
        if (initializedSiteId is null)
            throw new InvalidOperationException("Initialize Klaviyo before submitting analytics operations.");
    }
}
