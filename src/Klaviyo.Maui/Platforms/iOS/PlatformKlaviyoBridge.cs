using Klaviyo.Maui.Binding.iOS;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoBridge : IPlatformKlaviyoBridge
{
    public bool SupportsNullProperties => true;
    public bool SupportsIncrementalTimezone => false;
    public void Initialize(string siteId) => NativeKlaviyoBridge.Initialize(siteId);
    public void IdentifyEmail(string email) => NativeKlaviyoBridge.IdentifyEmail(email);
    public void TrackEvent(string name) => NativeKlaviyoBridge.TrackEvent(name);
    public void IdentifyProfile(string json) => NativeKlaviyoBridge.IdentifyProfile(json);
    public void UpdateProfile(string json) => NativeKlaviyoBridge.UpdateProfile(json);
    public void ResetProfile() => NativeKlaviyoBridge.ResetProfile();
    public KlaviyoProfileIdentifiers GetProfileIdentifiers() =>
        new(NativeKlaviyoBridge.GetEmail(), NativeKlaviyoBridge.GetPhoneNumber(), NativeKlaviyoBridge.GetExternalId());
    public void TrackEventPayload(string json) => NativeKlaviyoBridge.TrackEventPayload(json);
    public void Subscribe(string json) => NativeKlaviyoBridge.Subscribe(json);
}
