import Foundation
import KlaviyoSwift

@objc(KlaviyoMauiNativeBridge)
public final class KlaviyoBridge: NSObject {
    @objc(initializeWithSiteId:)
    public static func initialize(siteId: String) {
        _ = KlaviyoSDK().initialize(with: siteId)
    }

    @objc(identifyEmail:)
    public static func identifyEmail(_ email: String) {
        _ = KlaviyoSDK().set(email: email)
    }

    @objc(trackEvent:)
    public static func trackEvent(_ name: String) {
        KlaviyoSDK().create(event: Event(name: .customEvent(name)))
    }
}
