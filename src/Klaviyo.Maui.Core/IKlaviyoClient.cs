namespace Klaviyo.Maui;

/// <summary>Initializes Klaviyo and submits profile and event operations to its native SDK.</summary>
public interface IKlaviyoClient
{
    /// <summary>Initializes the native SDK with the public Site ID. Repeating the same ID is safe.</summary>
    void Initialize(string siteId);

    /// <summary>Sets the current profile's email address in the initialized SDK.</summary>
    void IdentifyEmail(string email);

    /// <summary>Submits a custom event to the native SDK without confirming delivery.</summary>
    void TrackEvent(string name);

    /// <summary>Identifies with a complete identifier set; a changed set may replace the native profile.</summary>
    void IdentifyProfile(KlaviyoProfile profile);

    /// <summary>Applies only supplied fields to the currently tracked native profile.</summary>
    void UpdateProfile(KlaviyoProfile profile);

    /// <summary>Resets native identity at logout; subsequent events can start a new anonymous history.</summary>
    void ResetProfile();

    /// <summary>Reads the current native identifiers. Pending native changes may not be reflected yet.</summary>
    KlaviyoProfileIdentifiers GetProfileIdentifiers();

    /// <summary>Submits an event for the current or anonymous profile without confirming delivery.</summary>
    void TrackEvent(KlaviyoEvent analyticsEvent);

    /// <summary>Requests list subscription for the current profile without confirming consent or delivery.</summary>
    void Subscribe(KlaviyoSubscription subscription);
}
