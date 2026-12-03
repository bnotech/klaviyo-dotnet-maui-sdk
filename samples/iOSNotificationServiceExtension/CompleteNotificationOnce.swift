import Foundation

final class CompleteNotificationOnce<Content> {
    private let lock = NSLock()
    private var completion: ((Content) -> Void)?

    init(_ completion: @escaping (Content) -> Void) {
        self.completion = completion
    }

    func finish(_ content: Content) {
        lock.lock()
        let callback = completion
        completion = nil
        lock.unlock()
        callback?(content)
    }
}

func preserveNotificationBadge<Content, Badge>(from rich: Content, in fallback: Content,
                                                at badge: ReferenceWritableKeyPath<Content, Badge>) {
    fallback[keyPath: badge] = rich[keyPath: badge]
}
