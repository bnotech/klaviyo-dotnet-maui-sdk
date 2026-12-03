using Klaviyo.Maui.Binding.iOS;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoBridge : IPlatformKlaviyoBridge
{
    public void Initialize(string siteId) => NativeKlaviyoBridge.Initialize(siteId);
    public void IdentifyEmail(string email) => NativeKlaviyoBridge.IdentifyEmail(email);
    public void TrackEvent(string name) => NativeKlaviyoBridge.TrackEvent(name);
}
