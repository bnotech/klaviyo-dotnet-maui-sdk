using Com.Bnotech.Klaviyo.Interop;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoBridge : IPlatformKlaviyoBridge
{
    internal static void ConfigureLifecycle(MauiAppBuilder builder) =>
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android =>
            android.OnApplicationCreate(application => KlaviyoBridge.RegisterForLifecycleCallbacks(application))));

    public void Initialize(string siteId) => KlaviyoBridge.Initialize(global::Android.App.Application.Context, siteId);
    public void IdentifyEmail(string email) => KlaviyoBridge.IdentifyEmail(email);
    public void TrackEvent(string name) => KlaviyoBridge.TrackEvent(name);
}
