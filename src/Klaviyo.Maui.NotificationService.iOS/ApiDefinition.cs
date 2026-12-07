using System;
using Foundation;
using ObjCRuntime;
using UserNotifications;

namespace Klaviyo.Maui.NotificationService.iOS;

[BaseType(typeof(NSObject), Name = "KlaviyoMauiNotificationServiceBridge"), Internal, DisableDefaultCtor]
interface NativeNotificationServiceBridge
{
    [Static, Export("receiveRequest:bestAttemptContent:completion:")]
    void Receive(UNNotificationRequest request, UNMutableNotificationContent bestAttemptContent,
        Action<UNNotificationContent> completion);

    [Static, Export("expireRequest:bestAttemptContent:completion:")]
    void Expire(UNNotificationRequest request, UNMutableNotificationContent bestAttemptContent,
        Action<UNNotificationContent> completion);
}
