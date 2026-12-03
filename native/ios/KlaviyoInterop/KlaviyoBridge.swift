import Foundation
import KlaviyoSwift
import UserNotifications

@objc(KlaviyoMauiNativeBridge)
public final class KlaviyoBridge: NSObject {
    @objc(registerDeepLinkHandler:)
    public static func registerDeepLinkHandler(_ handler: @escaping (String) -> Void) {
        KlaviyoSDK().registerDeepLinkHandler { handler($0.absoluteString) }
    }

    @objc(handleTrackingLink:)
    public static func handleTrackingLink(_ url: URL) -> Bool {
        KlaviyoSDK().handleUniversalTrackingLink(url)
    }

    @objc(getPushToken)
    public static func getPushToken() -> String? { KlaviyoSDK().pushToken }

    @objc(setDeviceToken:)
    public static func setDeviceToken(_ token: Data) { KlaviyoSDK().set(pushToken: token) }

    @objc(setPushToken:)
    public static func setPushToken(_ token: String) { KlaviyoSDK().set(pushToken: token) }

    @objc(setBadgeCount:)
    public static func setBadgeCount(_ count: Int) { KlaviyoSDK().setBadgeCount(count) }

    @objc(isKlaviyoNotification:)
    public static func isKlaviyoNotification(_ notification: UNNotification) -> Bool {
        notification.isKlaviyoNotification
    }

    @objc(handleNotificationResponse:completion:)
    public static func handleNotificationResponse(_ response: UNNotificationResponse, completion: @escaping () -> Void) -> Bool {
        KlaviyoSDK().handle(notificationResponse: response, withCompletionHandler: completion)
    }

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

    @objc(identifyProfile:)
    public static func identifyProfile(_ json: String) {
        let fields = payload(json)
        let location = (fields["location"] as? [String: Any]).map {
            Profile.Location(address1: $0["address1"] as? String,
                             address2: $0["address2"] as? String,
                             city: $0["city"] as? String,
                             country: $0["country"] as? String,
                             latitude: number($0["latitude"]),
                             longitude: number($0["longitude"]),
                             region: $0["region"] as? String,
                             zip: $0["zip"] as? String,
                             timezone: $0["timezone"] as? String)
        }
        KlaviyoSDK().set(profile: Profile(email: fields["email"] as? String,
                                          phoneNumber: fields["phoneNumber"] as? String,
                                          externalId: fields["externalId"] as? String,
                                          firstName: fields["firstName"] as? String,
                                          lastName: fields["lastName"] as? String,
                                          organization: fields["organization"] as? String,
                                          title: fields["title"] as? String,
                                          image: fields["image"] as? String,
                                          location: location,
                                          properties: fields["properties"] as? [String: Any]))
    }

    @objc(updateProfile:)
    public static func updateProfile(_ json: String) {
        let fields = payload(json)
        let sdk = KlaviyoSDK()
        if let email = fields["email"] as? String { _ = sdk.set(email: email) }
        if let phone = fields["phoneNumber"] as? String { _ = sdk.set(phoneNumber: phone) }
        if let externalId = fields["externalId"] as? String { _ = sdk.set(externalId: externalId) }
        let named: [(String, Profile.ProfileKey)] = [
            ("firstName", .firstName), ("lastName", .lastName), ("organization", .organization),
            ("title", .title), ("image", .image)
        ]
        let location: [(String, Profile.ProfileKey)] = [
            ("address1", .address1), ("address2", .address2), ("city", .city), ("country", .country),
            ("latitude", .latitude), ("longitude", .longitude), ("region", .region), ("zip", .zip)
        ]
        for (name, key) in named {
            if let value = fields[name] { _ = sdk.set(profileAttribute: key, value: value) }
        }
        if let values = fields["location"] as? [String: Any] {
            for (name, key) in location {
                if key == .latitude || key == .longitude {
                    if let value = number(values[name]) { _ = sdk.set(profileAttribute: key, value: value) }
                } else if let value = values[name] {
                    _ = sdk.set(profileAttribute: key, value: value)
                }
            }
        }
        for (name, value) in fields["properties"] as? [String: Any] ?? [:] {
            _ = sdk.set(profileAttribute: .custom(customKey: name), value: value)
        }
    }

    @objc(resetProfile)
    public static func resetProfile() {
        KlaviyoSDK().resetProfile()
    }

    @objc(getEmail)
    public static func getEmail() -> String? { KlaviyoSDK().email }

    @objc(getPhoneNumber)
    public static func getPhoneNumber() -> String? { KlaviyoSDK().phoneNumber }

    @objc(getExternalId)
    public static func getExternalId() -> String? { KlaviyoSDK().externalId }

    @objc(trackEventPayload:)
    public static func trackEventPayload(_ json: String) {
        let fields = payload(json)
        let name: Event.EventName
        switch fields["metric"] as? Int64 {
        case 1: name = .openedAppMetric
        case 2: name = .viewedProductMetric
        case 3: name = .addedToCartMetric
        case 4: name = .startedCheckoutMetric
        case nil: name = .customEvent(fields["name"] as! String)
        default: preconditionFailure("Unknown managed Klaviyo metric")
        }
        KlaviyoSDK().create(event: Event(name: name,
                                         properties: fields["properties"] as? [String: Any],
                                         value: number(fields["value"]),
                                         valueCurrency: fields["currency"] as? String,
                                         uniqueId: fields["uniqueId"] as? String))
    }

    @objc(subscribe:)
    public static func subscribe(_ json: String) {
        let fields = payload(json)
        let listId = fields["listId"] as! String
        let source = fields["customSource"] as? String
        let subscription: Subscription
        if let explicitChannels = fields["channels"] {
            let channels = explicitChannels as! [String: Int64]
            subscription = Subscription(listId: listId, channels: .init(
                email: channels["email"].map { .init(rawValue: Int($0)) },
                sms: channels["sms"].map { .init(rawValue: Int($0)) },
                whatsapp: channels["whatsapp"].map { .init(rawValue: Int($0)) }
            ), customSource: source)
        } else {
            subscription = .allAvailableMarketing(listId: listId, customSource: source)
        }
        KlaviyoSDK().create(subscription: subscription)
    }

    private static func payload(_ json: String) -> [String: Any] {
        // Only source-generated managed payloads enter this internal binding.
        try! AnalyticsPayload.decode(json)
    }

    private static func number(_ value: Any?) -> Double? {
        (value as? Double) ?? (value as? Int64).map(Double.init)
    }
}
