namespace Klaviyo.Maui;

/// <summary>Explicit opt-in control for the native Klaviyo geofencing integration.</summary>
/// <remarks>The host owns location consent and permissions. A return does not confirm monitoring or event delivery.</remarks>
public interface IKlaviyoGeofencing
{
    /// <summary>Requests geofence monitoring after successful Klaviyo initialization.</summary>
    void Register();

    /// <summary>Requests that Klaviyo stop geofence monitoring after successful initialization.</summary>
    /// <remarks>On iOS this is a no-op until registration has been requested in the current process.
    /// The pinned iOS SDK can resume after an OS authorization change; this is not a permanent permission revocation.</remarks>
    void Unregister();
}
