using Com.Bnotech.Klaviyo.Interop;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoGeofencing : IPlatformKlaviyoGeofencing
{
    public void Register() => KlaviyoBridge.RegisterGeofencing();
    public void Unregister() => KlaviyoBridge.UnregisterGeofencing();
}
