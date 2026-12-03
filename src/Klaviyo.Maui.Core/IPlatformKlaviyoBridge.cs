namespace Klaviyo.Maui;

internal interface IPlatformKlaviyoBridge
{
    bool SupportsNullProperties { get; }
    bool SupportsIncrementalTimezone { get; }
    void Initialize(string siteId);
    void IdentifyEmail(string email);
    void TrackEvent(string name);
    void IdentifyProfile(string json);
    void UpdateProfile(string json);
    void ResetProfile();
    KlaviyoProfileIdentifiers GetProfileIdentifiers();
    void TrackEventPayload(string json);
    void Subscribe(string json);
}
