import Foundation
import KlaviyoForms
import KlaviyoSwift

@objc(KlaviyoMauiFormsTokenRequest)
public final class KlaviyoFormsTokenRequest: NSObject {
    private let continuation: AsyncStream<String>.Continuation

    fileprivate init(_ continuation: AsyncStream<String>.Continuation) {
        self.continuation = continuation
    }

    @objc(setCancellationHandler:)
    public func setCancellationHandler(_ handler: @escaping @Sendable () -> Void) {
        continuation.onTermination = { termination in
            if case .cancelled = termination { handler() }
        }
    }

    @objc(complete:)
    public func complete(_ token: String?) {
        if let token { continuation.yield(token) }
        continuation.finish()
    }
}

@objc(KlaviyoMauiNativeFormsBridge)
public final class KlaviyoFormsBridge: NSObject {
    private enum TokenError: Error { case unavailable }

    @MainActor
    @objc(registerWithDefault:seconds:)
    public static func register(useDefault: Bool, seconds: Int32) {
        if useDefault {
            KlaviyoSDK().registerForInAppForms()
        } else {
            KlaviyoSDK().registerForInAppForms(
                configuration: InAppFormsConfig(sessionTimeoutDuration: TimeInterval(seconds)))
        }
    }

    @MainActor
    @objc(unregister)
    public static func unregister() {
        KlaviyoSDK().unregisterFromInAppForms()
    }

    @objc(setTokenProvider:)
    public static func setTokenProvider(_ provider: (@Sendable (KlaviyoFormsTokenRequest) -> Void)?) {
        guard let provider else {
            KlaviyoSDK().unregisterAuthTokenProvider()
            return
        }
        KlaviyoSDK().registerAuthTokenProvider {
            try Task.checkCancellation()
            let (stream, continuation) = AsyncStream<String>.makeStream(bufferingPolicy: .bufferingOldest(1))
            provider(KlaviyoFormsTokenRequest(continuation))
            var iterator = stream.makeAsyncIterator()
            let token = await iterator.next()
            try Task.checkCancellation()
            guard let token else { throw TokenError.unavailable }
            return token
        }
    }

    @MainActor
    @objc(setLifecycleHandler:)
    public static func setLifecycleHandler(_ handler: ((Int32, String, String, String?, String?) -> Void)?) {
        guard let handler else {
            KlaviyoSDK().unregisterFormLifecycleHandler()
            return
        }
        KlaviyoSDK().registerFormLifecycleHandler { event in
            switch event {
            case .formShown(let id, let name):
                handler(0, id, name, nil, nil)
            case .formDismissed(let id, let name):
                handler(1, id, name, nil, nil)
            case .formCtaClicked(let id, let name, let label, let url):
                handler(2, id, name, label, url.absoluteString)
            }
        }
    }
}
