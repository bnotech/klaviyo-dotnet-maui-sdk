import Foundation
import KlaviyoForms
import KlaviyoSwift

fileprivate enum FormsTokenOutcome: Sendable {
    case token(String)
    case failure(Int32)
}

@objc(KlaviyoMauiFormsTokenRequest)
public final class KlaviyoFormsTokenRequest: NSObject {
    private let continuation: AsyncStream<FormsTokenOutcome>.Continuation

    fileprivate init(_ continuation: AsyncStream<FormsTokenOutcome>.Continuation) {
        self.continuation = continuation
    }

    @objc(setCancellationHandler:)
    public func setCancellationHandler(_ handler: @escaping @Sendable () -> Void) {
        continuation.onTermination = { termination in
            if case .cancelled = termination { handler() }
        }
    }

    @objc(complete:failure:)
    public func complete(_ token: String?, failure: Int32) {
        continuation.yield(token.map(FormsTokenOutcome.token) ?? .failure(failure))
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
            let (stream, continuation) = AsyncStream<FormsTokenOutcome>.makeStream(bufferingPolicy: .bufferingOldest(1))
            provider(KlaviyoFormsTokenRequest(continuation))
            var iterator = stream.makeAsyncIterator()
            let outcome = await iterator.next()
            try Task.checkCancellation()
            switch outcome {
            case .token(let token): return token
            case .failure(2): throw URLError(.notConnectedToInternet)
            case .failure(3): throw CancellationError()
            default: throw TokenError.unavailable
            }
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
