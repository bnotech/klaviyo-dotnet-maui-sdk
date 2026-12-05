using Klaviyo.Maui.Binding.iOS;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoGeofencing : IPlatformKlaviyoGeofencing
{
    public void Register() => NativeKlaviyoGeofencingBridge.Register();
    public void Unregister() => NativeKlaviyoGeofencingBridge.Unregister();
}

internal sealed class PlatformKlaviyoIosGeofencingDiagnostics(KlaviyoGeofencing geofencing) : IKlaviyoIosGeofencingDiagnostics
{
    public Task<IReadOnlyList<KlaviyoGeofenceRegion>> GetCurrentGeofencesAsync() => geofencing.WithRegistration(Query);

    private static Task<IReadOnlyList<KlaviyoGeofenceRegion>> Query()
    {
        var completion = new TaskCompletionSource<IReadOnlyList<KlaviyoGeofenceRegion>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        NativeKlaviyoGeofencingBridge.GetCurrentGeofences(regions =>
        {
            var snapshot = new KlaviyoGeofenceRegion[regions.Length];
            for (var i = 0; i < regions.Length; i++)
            {
                var region = regions[i];
                snapshot[i] = new(region.Identifier, region.Latitude, region.Longitude, region.RadiusMeters);
            }
            completion.SetResult(Array.AsReadOnly(snapshot));
        });
        return completion.Task;
    }
}
