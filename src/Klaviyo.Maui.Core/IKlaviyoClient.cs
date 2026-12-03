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
}
