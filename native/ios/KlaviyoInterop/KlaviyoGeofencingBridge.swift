import CoreLocation
import Foundation
import KlaviyoSwift
@_spi(KlaviyoPrivate) import KlaviyoLocation

@objc(KlaviyoMauiGeofenceRegion)
public final class KlaviyoGeofenceRegion: NSObject {
    @objc public let identifier: String
    @objc public let latitude: Double
    @objc public let longitude: Double
    @objc public let radiusMeters: Double

    fileprivate init(region: CLCircularRegion) {
        identifier = region.identifier
        latitude = region.center.latitude
        longitude = region.center.longitude
        radiusMeters = region.radius
        super.init()
    }
}

@objc(KlaviyoMauiNativeGeofencingBridge)
public final class KlaviyoGeofencingBridge: NSObject {
    @objc public static func register() {
        KlaviyoSDK().registerGeofencing()
    }

    @objc public static func unregister() {
        KlaviyoSDK().unregisterGeofencing()
    }

    @objc(getCurrentGeofencesWithCompletion:)
    public static func getCurrentGeofences(completion: @escaping ([KlaviyoGeofenceRegion]) -> Void) {
        Task { @MainActor in
            let regions = await KlaviyoSDK().getCurrentGeofences()
            completion(regions.map(KlaviyoGeofenceRegion.init(region:)))
        }
    }
}
