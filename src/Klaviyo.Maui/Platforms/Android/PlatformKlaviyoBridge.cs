using Com.Bnotech.Klaviyo.Interop;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoBridge : IPlatformKlaviyoBridge
{
    public bool SupportsNullProperties => false;
    public bool SupportsIncrementalTimezone => true;

    internal static void ConfigureLifecycle(MauiAppBuilder builder) =>
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android =>
            android.OnApplicationCreate(application => KlaviyoBridge.RegisterForLifecycleCallbacks(application))));

    public void Initialize(string siteId) => KlaviyoBridge.Initialize(global::Android.App.Application.Context, siteId);
    public void IdentifyEmail(string email) => KlaviyoBridge.IdentifyEmail(email);
    public void TrackEvent(string name) => KlaviyoBridge.TrackEvent(name);
    public void IdentifyProfile(string json) => KlaviyoBridge.IdentifyProfile(json);
    public void UpdateProfile(string json) => KlaviyoBridge.UpdateProfile(json);
    public void ResetProfile() => KlaviyoBridge.ResetProfile();
    public KlaviyoProfileIdentifiers GetProfileIdentifiers() =>
        new(KlaviyoBridge.Email, KlaviyoBridge.PhoneNumber, KlaviyoBridge.ExternalId);
    public void TrackEventPayload(string json) => KlaviyoBridge.TrackEventPayload(json);
    public void Subscribe(string json) => KlaviyoBridge.Subscribe(json);
}
