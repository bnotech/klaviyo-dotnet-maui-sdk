namespace Klaviyo.Maui;

internal interface IPlatformKlaviyoBridge
{
    void Initialize(string siteId);
    void IdentifyEmail(string email);
    void TrackEvent(string name);
}
