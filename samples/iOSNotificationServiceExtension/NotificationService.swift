import KlaviyoSwiftExtension
import UserNotifications

final class NotificationService: UNNotificationServiceExtension {
    private var expire: (() -> Void)?

    override func didReceive(_ request: UNNotificationRequest,
                             withContentHandler contentHandler: @escaping (UNNotificationContent) -> Void) {
        let completion = CompleteNotificationOnce(contentHandler)
        // The extension product does not export the main SDK's payload classifier.
        guard let body = request.content.userInfo["body"] as? [String: Any], body["_k"] != nil,
              let content = request.content.mutableCopy() as? UNMutableNotificationContent,
              let fallback = request.content.mutableCopy() as? UNMutableNotificationContent else {
            completion.finish(request.content)
            return
        }

        expire = {
            KlaviyoExtensionSDK.handleNotificationServiceExtensionTimeWillExpireRequest(
                request: request, bestAttemptContent: fallback, contentHandler: completion.finish)
        }
        KlaviyoExtensionSDK.handleNotificationServiceDidReceivedRequest(
            request: request, bestAttemptContent: content, contentHandler: completion.finish)
        // The SDK updates the badge synchronously, before beginning any media download.
        preserveNotificationBadge(from: content, in: fallback, at: \.badge)
    }

    override func serviceExtensionTimeWillExpire() {
        expire?()
    }
}
