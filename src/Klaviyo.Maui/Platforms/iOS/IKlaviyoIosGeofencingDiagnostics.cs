namespace Klaviyo.Maui;

/// <summary>Diagnostic access to the Klaviyo regions currently monitored on iOS.</summary>
/// <remarks>Uses a deprecated, private Klaviyo SPI. Do not depend on it for production behavior.</remarks>
public interface IKlaviyoIosGeofencingDiagnostics
{
    /// <summary>Returns an unordered snapshot of the Klaviyo circular regions currently being monitored.</summary>
    /// <exception cref="InvalidOperationException">Registration has not been requested in this process
    /// or unregistration has since been requested.</exception>
    Task<IReadOnlyList<KlaviyoGeofenceRegion>> GetCurrentGeofencesAsync();
}

/// <summary>An iOS diagnostic snapshot of a circular Klaviyo geofence.</summary>
/// <param name="Identifier">The native region identifier.</param>
/// <param name="Latitude">The latitude of the center in degrees.</param>
/// <param name="Longitude">The longitude of the center in degrees.</param>
/// <param name="RadiusMeters">The radius in meters.</param>
public sealed record KlaviyoGeofenceRegion(string Identifier, double Latitude, double Longitude, double RadiusMeters);
