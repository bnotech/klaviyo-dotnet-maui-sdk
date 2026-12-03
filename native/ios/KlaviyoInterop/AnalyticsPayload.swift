import CoreFoundation
import Foundation

enum AnalyticsPayload {
    static func decode(_ json: String) throws -> [String: Any] {
        let value = try JSONSerialization.jsonObject(with: Data(json.utf8))
        guard let fields = value as? [String: Any] else {
            throw CocoaError(.coderReadCorrupt)
        }
        return fields.mapValues(unbox)
    }

    private static func unbox(_ value: Any) -> Any {
        switch value {
        case let object as [String: Any]:
            return object.mapValues(unbox)
        case let array as [Any]:
            return array.map(unbox)
        case let number as NSNumber:
            // NSNumber bridges integer zero and one to Bool; pass Swift values to AnyCodable.
            if CFGetTypeID(number) == CFBooleanGetTypeID() { return number.boolValue }
            if let integer = Int64(exactly: number) { return integer }
            if let integer = UInt64(exactly: number) { return integer }
            return number.doubleValue
        default:
            return value
        }
    }
}
