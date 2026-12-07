using Foundation;
using ObjCRuntime;
using UserNotifications;

namespace Klaviyo.Maui.NotificationService.iOS;

/// <summary>Processes Klaviyo rich notifications from an iOS notification service extension.</summary>
public abstract class KlaviyoNotificationServiceExtension : UNNotificationServiceExtension
{
    private static readonly NSString BodyKey = new("body");
    private static readonly NSString KlaviyoKey = new("_k");
    private readonly NotificationServiceDelivery<UNNotificationContent> _delivery = new();

    protected KlaviyoNotificationServiceExtension(NativeHandle handle) : base(handle)
    {
    }

    public sealed override void DidReceiveNotificationRequest(UNNotificationRequest request,
        Action<UNNotificationContent> contentHandler)
    {
        var content = request.Content;
        var isKlaviyo = content.UserInfo.ObjectForKey(BodyKey) is NSDictionary body && body.ContainsKey(KlaviyoKey);
        _delivery.Receive(content, isKlaviyo,
            () => content.MutableCopy() as UNMutableNotificationContent,
            (rich, finish) => NativeNotificationServiceBridge.Receive(request, (UNMutableNotificationContent)rich, finish),
            (fallback, finish) => NativeNotificationServiceBridge.Expire(request, (UNMutableNotificationContent)fallback, finish),
            (rich, fallback) => ((UNMutableNotificationContent)fallback).Badge = rich.Badge,
            contentHandler);
    }

    public sealed override void TimeWillExpire() => _delivery.Expire();
}
