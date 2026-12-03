import Foundation

@main
struct SwiftAnalyticsPayloadTests {
    static func main() throws {
        let payload = try AnalyticsPayload.decode("""
            {"zero":0,"one":1,"flag":true,"nested":[1,false,{"value":1.5,"clear":null}]}
            """)
        precondition(payload["zero"] as? Int64 == 0 && !(payload["zero"] is Bool))
        precondition(payload["one"] as? Int64 == 1 && !(payload["one"] is Bool))
        precondition(payload["flag"] as? Bool == true && !(payload["flag"] is Int64))
        let nested = payload["nested"] as! [Any]
        precondition(nested[0] as? Int64 == 1 && !(nested[0] is Bool))
        precondition(nested[1] as? Bool == false)
        let map = nested[2] as! [String: Any]
        precondition(map["value"] as? Double == 1.5)
        precondition(map["clear"] is NSNull)
    }
}
