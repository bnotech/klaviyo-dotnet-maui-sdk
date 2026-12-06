# Host App Responsibilities

This SDK validates inputs before native dispatch, contains host-callback exceptions, and marshals every native callback to the UI thread. It does not install global exception handlers and does not report crashes: a crash in Klaviyo code is a crash in your app, so the app owns the process-level safety net.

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

- **iOS**: An unhandled exception on the main thread terminates the app through UIKit's exception handler before managed reporting runs; report it from a crash reporter attached at the native level. Exceptions on non-UI threads are reported through `AppDomain.CurrentDomain.UnhandledException`.
- **Android**: An exception that escapes the top of a thread reaches the Android runtime's uncaught-exception handler and terminates the process. Install a `Thread.UncaughtExceptionHandler` that forwards to your crash reporter.

## Crash reporting

- Attach a crash reporter (for example, Sentry or Firebase Crashlytics) at app start, before the first Klaviyo call.
- Upload debug symbols for symbolication: the dSYM of the iOS build artifact and the ProGuard/R8 mapping file of the Android build. Without them, crashes in trimmed or native code surface as unreadable addresses.

## Main-thread hygiene

Host callbacks — deep link routes and In-App Forms lifecycle events — run on the UI thread. Keep them fast: navigation and small UI updates; defer expensive work to the background. Register and unregister In-App Forms on the UI thread only.

## Pre-ship checklist

| # | Item |
|---|---|
| 1 | Global handlers installed and forwarded to the crash reporter: `AppDomain.CurrentDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`, and on Android a `Thread.UncaughtExceptionHandler`. |
| 2 | Crash reporter attached at app start with debug symbol upload (iOS dSYM, Android R8 mapping). |
| 3 | Deep link route handler installed on the UI thread before navigation is ready; the handler never blocks the UI thread. |
| 4 | In-App Forms lifecycle handler removed when the observing page tears down. |
| 5 | Push callbacks forward exactly once and complete iOS response handlers exactly once; push ownership (Manual/Automatic) matches the app's APNs/FCM setup. |
| 6 | Release build verified on a device with a disposable Klaviyo test account. Permissions, OS link association, and live delivery are not covered by the package smoke build. |

See [Push Notifications](push-and-deep-links.md), [In-App Forms](in-app-forms.md), and the [Sample App](../README.md#sample-app) for the wiring these items assume.
