import Foundation

@main
struct SwiftNotificationCompletionTests {
    static func main() {
        var delivered = [String]()
        let expiryWins = CompleteNotificationOnce<String> { delivered.append($0) }
        expiryWins.finish("fallback")
        expiryWins.finish("late rich media")
        precondition(delivered == ["fallback"])

        let mediaWins = CompleteNotificationOnce<String> { delivered.append($0) }
        mediaWins.finish("rich media")
        mediaWins.finish("unused fallback")
        precondition(delivered == ["fallback", "rich media"])

        final class Content { var badge: Int? }
        let original = Content()
        let rich = Content()
        rich.badge = 3
        preserveNotificationBadge(from: rich, in: original, at: \.badge)
        precondition(original.badge == 3)
        print("Notification completion: 3 scenarios passed")
    }
}
