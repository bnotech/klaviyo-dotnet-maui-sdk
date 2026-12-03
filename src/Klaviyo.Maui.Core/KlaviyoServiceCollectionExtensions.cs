using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Klaviyo.Maui;

internal static class KlaviyoServiceCollectionExtensions
{
    internal static IServiceCollection AddKlaviyoCore(
        this IServiceCollection services, Func<IPlatformKlaviyoBridge> createBridge)
    {
        services.TryAddSingleton<IKlaviyoClient>(_ => new KlaviyoClient(createBridge()));
        return services;
    }
}
