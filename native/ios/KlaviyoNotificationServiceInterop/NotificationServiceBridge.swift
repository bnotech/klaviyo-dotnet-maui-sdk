import KlaviyoSwiftExtension
import UserNotifications

@objc(KlaviyoMauiNotificationServiceBridge)
public final class NotificationServiceBridge: NSObject {
    @objc(receiveRequest:bestAttemptContent:completion:)
    public static func receive(_ request: UNNotificationRequest,
                               bestAttemptContent: UNMutableNotificationContent,
                               completion: @escaping (UNNotificationContent) -> Void) {
        KlaviyoExtensionSDK.handleNotificationServiceDidReceivedRequest(
            request: request, bestAttemptContent: bestAttemptContent, contentHandler: completion)
    }

    @objc(expireRequest:bestAttemptContent:completion:)
    public static func expire(_ request: UNNotificationRequest,
                              bestAttemptContent: UNMutableNotificationContent,
                              completion: @escaping (UNNotificationContent) -> Void) {
        KlaviyoExtensionSDK.handleNotificationServiceExtensionTimeWillExpireRequest(
            request: request, bestAttemptContent: bestAttemptContent, contentHandler: completion)
    }
}
