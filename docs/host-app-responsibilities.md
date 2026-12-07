# Host App Responsibilities

This SDK validates inputs before native dispatch, contains exceptions from host callbacks, and runs deep link routes and In-App Forms lifecycle events on the UI thread; the Forms token provider can run off the UI thread. It does not install global exception handlers and does not report crashes. Call failures such as an `Initialize` bridge exception still propagate to the caller, and whatever the cause, a crash in the process is reported by the app: the app owns the process-level safety net.

## What the SDK guarantees

- Input validation fails before native dispatch with a descriptive `ArgumentException` (blank identifiers, reserved property keys, non-finite numbers).
- Exceptions thrown by deep link route handlers and In-App Forms lifecycle handlers are contained and traced; later routes and events are still delivered.
- No SDK call blocks the calling thread with `.Result`, `.Wait()`, or a sleep.
- Analytics payloads are serialized with source-generated JSON and no reflection; the library is trim-safe.

## Global exception handlers

Install process-level handlers where your app starts (`MauiProgram` or the entry point) and forward them to your crash reporter:

```csharp
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
    CrashReporter.Capture(e.ExceptionObject as Exception, "unhandled-exception");

TaskScheduler.UnobservedTaskException += (_, e) =>
{
    CrashReporter.Capture(e.Exception, "unobserved-task");
    e.SetObserved();
};
```

These are a safety net, not a substitute for local error handling. In .NET 5+, an unobserved task exception no longer terminates the process, but without a handler the failure is lost silently. Platform notes:

- **iOS**: A managed exception thrown on the main thread is intercepted at the managed/native boundary, raises `Runtime.MarshalManagedException`, and is converted to an Objective-C exception that the UIKit run loop logs and aborts over. Subscribe to `Runtime.MarshalManagedException` for managed telemetry of main-thread failures and attach a crash reporter at the native level for the resulting abort. An unhandled managed exception on a non-UI thread is reported through `AppDomain.CurrentDomain.UnhandledException`.
- **Android**: An exception that escapes the top of a thread reaches the Android runtime's uncaught-exception handler and terminates the process. Install a `Thread.UncaughtExceptionHandler` that forwards to your crash reporter.

## Crash reporting

- Attach a crash reporter (for example, Sentry or Firebase Crashlytics) at app start, before the first Klaviyo call.
- Upload the symbols the crash reporter needs to symbolicate every frame type: managed PDBs for .NET frames, the dSYM of the iOS build artifact, the ProGuard/R8 mapping file for Android Java/Kotlin frames, and the Android native symbols for native frames. The R8 mapping alone cannot symbolicate managed or native addresses. Without matching managed and native symbols, crashes in managed, trimmed, or native code surface as unreadable addresses.

## Main-thread hygiene

Host callbacks — deep link routes and In-App Forms lifecycle events — run on the UI thread. Keep them fast: navigation and small UI updates; defer expensive work to the background. Register and unregister In-App Forms on the UI thread only. The Forms token provider can run off the UI thread: fetch the token from your authenticated backend and honor the cancellation token, but do not access UI objects from it.

## Pre-ship checklist

| # | Item |
|---|---|
| 1 | Global handlers installed and forwarded to the crash reporter: `AppDomain.CurrentDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`, a `Thread.UncaughtExceptionHandler` on Android, and a `Runtime.MarshalManagedException` handler for main-thread managed exceptions on iOS. |
| 2 | Crash reporter attached at app start with debug symbol upload (managed PDBs, iOS dSYM, Android R8 mapping, Android native symbols). |
| 3 | `IKlaviyoDeepLinks` resolved early and `SetHandler` installed on the UI thread only when navigation is ready; the handler never blocks the UI thread. |
| 4 | In-App Forms lifecycle handler removed when the observing page tears down. |
| 5 | Push callbacks forward exactly once and complete iOS response handlers exactly once; push ownership (Manual/Automatic) matches the app's APNs/FCM setup. |
| 6 | Release build verified on a device with a disposable Klaviyo test account. Permissions, OS link association, and live delivery are not covered by the package smoke build. |
| 7 | If iOS rich push is enabled, verify the signed app contains the [notification service extension](../samples/Klaviyo.Maui.Sample.NotificationService/README.md), that both profiles and entitlements share the App Group, and that a real APNs alert preserves text and badge when media fails. |

See [Push Notifications](push-and-deep-links.md), [In-App Forms](in-app-forms.md), and the [Sample App](../README.md#sample-app) for the wiring these items assume.
