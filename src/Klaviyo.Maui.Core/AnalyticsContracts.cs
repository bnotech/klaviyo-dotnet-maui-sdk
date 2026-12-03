namespace Klaviyo.Maui;

/// <summary>Identifiers, named attributes and custom attributes for a Klaviyo profile.</summary>
public sealed record KlaviyoProfile
{
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? ExternalId { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? Organization { get; init; }
    public string? Title { get; init; }
    public string? Image { get; init; }
    public KlaviyoLocation? Location { get; init; }

    /// <summary>JSON-compatible values. An absent key leaves it unchanged in an update.</summary>
    public IReadOnlyDictionary<string, object?>? Properties { get; init; }
}

public sealed record KlaviyoLocation
{
    public string? Address1 { get; init; }
    public string? Address2 { get; init; }
    public string? City { get; init; }
    public string? Country { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public string? Region { get; init; }
    public string? Zip { get; init; }
    public string? Timezone { get; init; }
}

public sealed record KlaviyoProfileIdentifiers(string? Email, string? PhoneNumber, string? ExternalId);

public enum KlaviyoMetric { OpenedApp = 1, ViewedProduct = 2, AddedToCart = 3, StartedCheckout = 4 }

/// <summary>A custom or standard metric. The pinned SDKs choose the event timestamp.</summary>
public sealed record KlaviyoEvent
{
    /// <summary>Creates an event with a custom name.</summary>
    /// <param name="name">Event name. The pinned iOS SDK documents a length of fewer than 128 characters.</param>
    public KlaviyoEvent(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    public KlaviyoEvent(KlaviyoMetric metric)
    {
        if (!Enum.IsDefined(metric))
            throw new ArgumentOutOfRangeException(nameof(metric));
        Metric = metric;
    }

    public string? Name { get; }
    public KlaviyoMetric? Metric { get; }
    public double? Value { get; init; }
    public string? Currency { get; init; }
    public string? UniqueId { get; init; }
    public IReadOnlyDictionary<string, object?>? Properties { get; init; }
}

[Flags]
public enum KlaviyoEmailConsent { Marketing = 1, OpenTracking = 2 }

[Flags]
public enum KlaviyoMessagingConsent { Marketing = 1, Transactional = 2 }

public sealed record KlaviyoSubscriptionChannels(
    KlaviyoEmailConsent? Email = null,
    KlaviyoMessagingConsent? Sms = null,
    KlaviyoMessagingConsent? Whatsapp = null);

/// <summary>A request for consent on the currently tracked profile.</summary>
public sealed class KlaviyoSubscription
{
    public KlaviyoSubscription(string listId, KlaviyoSubscriptionChannels channels, string? customSource = null)
        : this(listId, customSource, channels ?? throw new ArgumentNullException(nameof(channels))) { }

    private KlaviyoSubscription(string listId, string? customSource, KlaviyoSubscriptionChannels? channels) =>
        (ListId, CustomSource, Channels) = (listId, customSource, channels);

    public string ListId { get; }
    public KlaviyoSubscriptionChannels? Channels { get; }
    public string? CustomSource { get; }

    /// <summary>Deliberately request the native SDK's broad marketing consent for available identifiers.</summary>
    public static KlaviyoSubscription AllAvailableMarketing(string listId, string? customSource = null) =>
        new(listId, customSource, null);
}
