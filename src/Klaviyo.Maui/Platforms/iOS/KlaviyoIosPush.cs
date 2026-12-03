using Foundation;
using Klaviyo.Maui.Binding.iOS;
using UserNotifications;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoPush : IKlaviyoPush
{
    public string? Token => NativeKlaviyoBridge.GetPushToken();
}

/// <summary>Typed hooks for app-owned APNs callbacks. The host requests permission and registers with APNs.</summary>
public static class KlaviyoIosPush
{
    public static bool ForwardDeviceToken(NSData token)
    {
        ArgumentNullException.ThrowIfNull(token);
        if (token.Length == 0) throw new ArgumentException("APNs device token must not be empty.", nameof(token));
        return PushForwarding.TryManual(Ownership("klaviyo_automatic_push_token_forwarding"), () =>
        {
            NativeKlaviyoBridge.SetDeviceToken(token);
            return true;
        });
    }

    public static bool ForwardDeviceToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        return PushForwarding.TryManual(Ownership("klaviyo_automatic_push_token_forwarding"), () =>
        {
            NativeKlaviyoBridge.SetPushToken(token);
            return true;
        });
    }

    /// <summary>When true, Klaviyo owns this response's completion. When false, the host must complete it.</summary>
    public static bool TryHandleResponse(UNNotificationResponse response, Action completion)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(completion);
        return PushForwarding.TryManual(Ownership("klaviyo_automatic_push_open_tracking"),
            () => NativeKlaviyoBridge.HandleNotificationResponse(response, completion));
    }

    public static bool IsKlaviyoNotification(UNNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);
        return NativeKlaviyoBridge.IsKlaviyoNotification(notification);
    }

    /// <summary>Reads host-owned custom data in a visible or background APNs payload; does not complete the callback.</summary>
    public static NSDictionary? GetCustomData(NSDictionary userInfo)
    {
        ArgumentNullException.ThrowIfNull(userInfo);
        return userInfo[new NSString("key_value_pairs")] as NSDictionary;
    }

    /// <summary>Updates the native badge and App Group store. The App Group is required by Klaviyo.</summary>
    public static void SetBadgeCount(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        NativeKlaviyoBridge.SetBadgeCount(count);
    }

    private static KlaviyoPushOwnership Ownership(string key) =>
        NSBundle.MainBundle.ObjectForInfoDictionary(key) is NSNumber { BoolValue: true }
            ? KlaviyoPushOwnership.Automatic : KlaviyoPushOwnership.Manual;
}
