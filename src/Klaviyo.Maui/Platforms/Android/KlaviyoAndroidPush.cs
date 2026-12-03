using Android.Content;
using Android.Content.PM;
using Com.Bnotech.Klaviyo.Interop;
using Firebase.Messaging;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoPush : IKlaviyoPush
{
    public string? Token => KlaviyoBridge.PushToken;
}

/// <summary>Typed hooks for apps with their own Firebase messaging service or activity handlers.</summary>
public static class KlaviyoAndroidPush
{
    public static bool IsNotificationIntent(Intent intent)
    {
        ArgumentNullException.ThrowIfNull(intent);
        return KlaviyoBridge.IsKlaviyoNotificationIntent(intent);
    }

    /// <summary>Gets the native tap destination, including when a launcher intent has no data URI.</summary>
    public static Uri? GetNotificationLink(Intent intent)
    {
        ArgumentNullException.ThrowIfNull(intent);
        return PushForwarding.NotificationDestination(
            intent.GetStringExtra("com.klaviyo.Button Action"), () => KlaviyoBridge.GetNotificationLink(intent));
    }

    public static bool ForwardToken(Context context, string token)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        return PushForwarding.TryManual(Ownership(context, "automatic_push_token_forwarding"), () =>
        {
            KlaviyoBridge.PushToken = token;
            return true;
        });
    }

    public static bool IsKlaviyoMessage(RemoteMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return KlaviyoBridge.IsKlaviyoMessage(message);
    }

    public static bool IsVisibleNotification(RemoteMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return IsKlaviyoMessage(message) && KlaviyoBridge.IsKlaviyoNotification(message);
    }

    public static IDictionary<string, string>? GetCustomData(RemoteMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return KlaviyoBridge.GetCustomData(message);
    }

    /// <summary>Displays an eligible message with the native rich media, actions and channel rules.</summary>
    public static bool TryDisplayNotification(Context context, RemoteMessage message)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(message);
        return KlaviyoBridge.DisplayNotification(context, message);
    }

    /// <summary>Tracks a manual Klaviyo notification or action tap. Does not consume or mutate the intent.</summary>
    public static bool TryHandleOpen(Context context, Intent intent)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(intent);
        return PushForwarding.TryManual(Ownership(context, "automatic_push_open_tracking"), () =>
        {
            if (!KlaviyoBridge.IsKlaviyoNotificationIntent(intent)) return false;
            KlaviyoBridge.HandlePush(intent);
            return true;
        });
    }

    private static KlaviyoPushOwnership Ownership(Context context, string key) =>
        context.PackageName is { } package && context.PackageManager?
            .GetApplicationInfo(package, PackageInfoFlags.MetaData)?.MetaData?
            .GetBoolean("com.klaviyo.push." + key, false) == true
            ? KlaviyoPushOwnership.Automatic : KlaviyoPushOwnership.Manual;
}
