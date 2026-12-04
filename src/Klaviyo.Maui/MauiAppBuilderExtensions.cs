using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Klaviyo.Maui;

public static class MauiAppBuilderExtensions
{
    /// <summary>Registers one <see cref="IKlaviyoClient"/> without supplying a Site ID or requesting permissions.</summary>
    public static MauiAppBuilder UseKlaviyo(this MauiAppBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
#if ANDROID
        if (!builder.Services.Any(descriptor => descriptor.ServiceType == typeof(LifecycleRegistration)))
        {
            builder.Services.TryAddSingleton<LifecycleRegistration>();
            PlatformKlaviyoBridge.ConfigureLifecycle(builder);
        }
#endif
        builder.Services.AddKlaviyoCore(static () => new PlatformKlaviyoBridge());
        builder.Services.TryAddSingleton<IKlaviyoPush, PlatformKlaviyoPush>();
        builder.Services.TryAddSingleton<IKlaviyoDeepLinks, PlatformKlaviyoDeepLinks>();
        builder.Services.TryAddSingleton<IKlaviyoInAppForms>(services => new KlaviyoInAppForms(
            new PlatformKlaviyoInAppForms(),
            () =>
            {
                if (services.GetRequiredService<IKlaviyoClient>() is not KlaviyoClient client)
                    throw new InvalidOperationException("In-App Forms requires the Klaviyo SDK client registered by UseKlaviyo.");
                client.EnsureInitializedForForms();
            }));
        return builder;
    }

#if ANDROID
    private sealed class LifecycleRegistration;
#endif
}
