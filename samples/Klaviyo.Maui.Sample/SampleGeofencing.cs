using Klaviyo.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace Klaviyo.Maui.Sample;

internal sealed class SampleGeofencing(IKlaviyoClient client, IKlaviyoGeofencing geofencing)
{
    private const string OptedInSiteIdKey = "geofencing.optedInSiteId";
    private bool registrationRequested;
    private bool unregisterPending;

    internal string? SiteId { get; private set; }
    internal string? LaunchStatus { get; private set; }

    internal void Initialize(string siteId)
    {
        client.Initialize(siteId);
        SiteId = siteId;
    }

    internal void RestoreAtLaunch()
    {
        var optedInSiteId = Preferences.Default.Get(OptedInSiteIdKey, "");
        if (string.IsNullOrEmpty(optedInSiteId))
            return;

        try
        {
            Initialize(optedInSiteId);
            LaunchStatus = ApplySavedOptIn();
        }
        catch (Exception error)
        {
            LaunchStatus = $"Could not restore geofencing ({error.GetType().Name}).";
        }
    }

    internal string? ApplySavedOptIn()
    {
        if (SiteId is null || SiteId != Preferences.Default.Get(OptedInSiteIdKey, ""))
            return null;
        if (!HasRequiredLocation())
        {
            if (registrationRequested)
                Stop();
            return "Geofencing is paused: precise background location is not granted.";
        }
        if (registrationRequested && !unregisterPending)
            return null;

        Start();
        return "Native geofencing registration requested; monitoring is not confirmed.";
    }

    internal bool Enable()
    {
        if (SiteId is not { } siteId)
            throw new InvalidOperationException("Initialize Klaviyo first.");
        if (!HasRequiredLocation())
            return false;
        if (!registrationRequested || unregisterPending)
            Start();
        Preferences.Default.Set(OptedInSiteIdKey, siteId);
        return true;
    }

    internal bool Disable()
    {
        var hadOptIn = Preferences.Default.ContainsKey(OptedInSiteIdKey);
        Preferences.Default.Remove(OptedInSiteIdKey);
        if (SiteId is null || (!hadOptIn && !registrationRequested && !unregisterPending))
            return false;

        Stop();
        return true;
    }

    private void Start()
    {
        geofencing.Register();
        registrationRequested = true;
        unregisterPending = false;
    }

    private void Stop()
    {
        unregisterPending = true;
        geofencing.Unregister();
        unregisterPending = false;
        registrationRequested = false;
    }

    internal static async Task<string> RequestLocationAsync(bool background)
    {
        if (background && !HasPreciseForegroundLocation())
            return "Grant precise foreground location first.";
        if (!background)
        {
            var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            return HasPreciseForegroundLocation() ? "Precise foreground location granted."
                : $"Precise foreground location not granted ({status}); check the app's location settings.";
        }

#if IOS
        await Permissions.RequestAsync<Permissions.LocationAlways>();
#elif ANDROID
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
            await Permissions.RequestAsync<BackgroundLocationPermission>();
#endif
        return HasRequiredLocation() ? "Precise background location granted."
            : "Background location is not granted. In app settings, allow location at all times with precise accuracy.";
    }

    private static bool HasPreciseForegroundLocation()
    {
#if IOS
        using var manager = new CoreLocation.CLLocationManager();
        return (manager.AuthorizationStatus is CoreLocation.CLAuthorizationStatus.AuthorizedWhenInUse
            or CoreLocation.CLAuthorizationStatus.AuthorizedAlways)
            && manager.AccuracyAuthorization == CoreLocation.CLAccuracyAuthorization.FullAccuracy;
#elif ANDROID
        return HasAndroidPermission(Android.Manifest.Permission.AccessFineLocation);
#endif
    }

    private static bool HasRequiredLocation()
    {
#if IOS
        using var manager = new CoreLocation.CLLocationManager();
        return manager.AuthorizationStatus == CoreLocation.CLAuthorizationStatus.AuthorizedAlways
            && manager.AccuracyAuthorization == CoreLocation.CLAccuracyAuthorization.FullAccuracy;
#elif ANDROID
        return HasPreciseForegroundLocation() && (!OperatingSystem.IsAndroidVersionAtLeast(29)
            || HasAndroidPermission(Android.Manifest.Permission.AccessBackgroundLocation));
#endif
    }

#if ANDROID
    private static bool HasAndroidPermission(string permission) =>
        Android.App.Application.Context.CheckSelfPermission(permission) == Android.Content.PM.Permission.Granted;

    private sealed class BackgroundLocationPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            OperatingSystem.IsAndroidVersionAtLeast(29)
                ? [(Android.Manifest.Permission.AccessBackgroundLocation, true)] : [];
    }
#endif
}
