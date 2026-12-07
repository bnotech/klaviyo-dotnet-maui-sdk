# Push notifications and deep links

The host app controls permission prompts, Firebase/APNs setup, and navigation. `UseKlaviyo()` registers `IKlaviyoPush` (the token Klaviyo currently knows) and `IKlaviyoDeepLinks` via DI. Neither service grants permission or confirms campaign delivery. Configure the public Site ID before forwarding tokens; initialize early in production. The sample uses a disposable Site ID entered at runtime.

## Push Notifications

### Prerequisites

Complete [installation](../README.md#installation) and [initialization](../README.md#initialization), then configure the native push provider for the app's bundle ID or application ID. Use a provisioned test device and a Klaviyo test account for delivery checks. Choose an owner for each token, receipt, and open callback before enabling any automatic behavior.

### iOS: choose who forwards each callback

Enable the Push Notifications capability for the host bundle ID, sign with a provisioning profile with `aps-environment`, and configure APNs for that app in Klaviyo. Request authorization and call `RegisterForRemoteNotifications()` on the host's schedule. Token refresh uses the same APNs delegate callback as initial registration.

| Callback | Manual (sample default) | Automatic (opt-in) |
|---|---|---|
| APNs registration and refresh | Forward `NSData` with `KlaviyoIosPush.ForwardDeviceToken` from `application:didRegisterForRemoteNotificationsWithDeviceToken:`. | Set `klaviyo_automatic_push_token_forwarding` to Boolean `YES` in the host `Info.plist`. Do not manually forward. |
| Notification response, including action buttons | Call `KlaviyoIosPush.TryHandleResponse(response, complete)`. If it returns `true`, Klaviyo completes it. Otherwise continue the host path and call `complete` once. | Set `klaviyo_automatic_push_open_tracking` to Boolean `YES`. The native proxy tracks the response and forwards it to the host delegate. The host still completes its callback once. |
| Foreground presentation | Host chooses presentation options; `IsKlaviyoNotification` identifies a Klaviyo notification. | The host delegate still owns its presentation policy. If no host delegate handles it, the native SDK provides its default foreground presentation. |
| Silent or alert with `content-available` | Enable Background Modes → Remote notifications. Implement the app delegate's background fetch callback and complete with the host's result. | Same host callback is required. Automatic forwarding does not intercept it. |

`GetCustomData(userInfo)` reads `key_value_pairs` for either visible or background payloads; do not log the payload or assume its presence proves origin. `SetBadgeCount` uses the native App Group badge store. `klaviyo_badge_autoclearing` controls the native auto-clear policy. For rich attachments, dynamic actions, and campaign badges, add the opt-in [C# notification service extension](../samples/Klaviyo.Maui.Sample.NotificationService/README.md) or use the [Swift fallback](../samples/iOSNotificationServiceExtension/README.md). Neither is included in the default app.

### Android: choose one FCM service

Configure Firebase for the exact application ID, supply the Firebase configuration using the host's `GoogleServicesJson` build item or configure Firebase through the host's existing setup, and configure FCM credentials in Klaviyo. On Android 13 (API 33) and later, request `POST_NOTIFICATIONS` on the host's schedule when targeting API 33 or later. This runtime permission does not change the SDK's minimum Android version. The Android package includes the Firebase Messaging binding but defaults its `firebase_messaging_auto_init_enabled` metadata to `false` so adding Klaviyo analytics does not turn on Firebase token collection. Apps already using FCM should explicitly preserve their intended policy: set the host metadata (use `tools:replace="android:value"` if needed), or enable `FirebaseMessaging.Instance.AutoInitEnabled` after consent. Firebase preserves previously persisted settings. Set the Klaviyo automatic-token flag only where proactive token retrieval is permitted; it is separate from Firebase auto-init.

**Manual (sample default).** Keep the host Firebase service, and explicitly set `com.klaviyo.push.automatic_push_token_forwarding` and `com.klaviyo.push.automatic_push_open_tracking` to `false` in the application's manifest metadata. Get the current FCM token after initialization and forward it and subsequent `OnNewToken` callbacks with `KlaviyoAndroidPush.ForwardToken`. In `OnMessageReceived(RemoteMessage)` leave other providers' messages on the existing host path. For Klaviyo messages, `GetCustomData` extracts native key-value pairs, and `TryDisplayNotification` uses native rendering for eligible visible notifications, including channels, images and action buttons. Call it from a worker thread; it may download media. Silent messages have no display; decide what app work to run from the custom data. The host may also render its own notifications and use its own routing.

**Automatic (sample variant).** Remove the sample host `HostMessagingService` registration (or disable it through the app manifest); enable the packaged service and set both flags to `true`. If the app must keep a separate FCM service for another provider, use manual receipt integration instead of registering two services for the same event. Token forwarding and open tracking can also be chosen independently.

```xml
<application>
    <service android:name="com.klaviyo.pushFcm.KlaviyoPushService"
             android:enabled="true" android:exported="false"
             tools:replace="android:enabled" />
    <meta-data android:name="com.klaviyo.push.automatic_push_token_forwarding" android:value="true" />
    <meta-data android:name="com.klaviyo.push.automatic_push_open_tracking" android:value="true" />
</application>
```

Declare `xmlns:tools="http://schemas.android.com/tools"` on the manifest. The bundled Klaviyo service is disabled by default; its trampoline and initializer remain present. The automatic service displays standard notifications but does not run your custom-data business logic. Native notification counts are launcher-dependent; there is no cross-platform badge API.

### Verify push delivery

On a provisioned device, read `IKlaviyoPush.Token` after initialization and token registration to check the token known to the native SDK. If it is missing, check APNs registration and forwarding on iOS, or Firebase configuration and the token collection policy on Android. A token is not proof of delivery. Use your Klaviyo test account to send a notification, verify receipt and open behavior, and confirm that the host and Klaviyo do not process the same callback twice. Test rich media, silent delivery, and badges separately where the host supports them.

## Deep Linking

### Deep links and navigation

Resolve `IKlaviyoDeepLinks` early, before native callbacks. Install `SetHandler` on the UI thread when navigation is ready; destinations that arrive beforehand are queued in arrival order (up to 32). Validate destination schemes, hosts and routes before navigating. Do not send resolved destinations back into the tracking resolver.

Pass only incoming HTTP(S) URLs on your configured tracking host to `TryHandleTrackingLink`. The pinned native SDK recognizes and resolves the tracking format; `true` means it accepted the URL for resolution, not that navigation or tracking succeeded. Keep other URLs with the host. A regular app-scheme URL goes directly to your navigation code, not to the tracking resolver.

- **iOS:** add your URL scheme to `CFBundleURLTypes`, and add `applinks:<tracking-domain>` to the host's Associated Domains entitlement. Serve the matching `apple-app-site-association` for the host's Team ID, bundle ID and tracking paths. For a scene-based app, read both `UrlContexts` and `UserActivities` in `SceneWillConnect`, and use `SceneOpenUrl` and `SceneContinueUserActivity` for warm callbacks. For an app without scenes, use its app-delegate URL and browsing-activity callbacks instead. Do not forward the same delivery from both delegate families.
- **Android:** register a separate `VIEW`/`BROWSABLE` intent filter for the app scheme and a verified HTTPS filter for the tracking domain/path. Serve `/.well-known/assetlinks.json` with the package and signing certificate SHA-256. Read the initial intent on `OnCreate` and fresh deliveries on `OnNewIntent`; don't replay the initial intent on activity recreation. In manual mode use `TryHandleOpen` once for notification intents; when the native handler dispatches the intent's data URI, do not navigate that URI a second time. In automatic mode the trampoline owns tracking; route the host intent with `GetNotificationLink`, which also covers a launcher intent with no data URI. For non-notification intents process or ignore ordinary URLs as your app normally would.

### Verify deep linking

- **Local routing:** Open `klaviyomauisample://product/42` to check the sample's app-scheme navigation without a Klaviyo account.
- **Tracking links:** Replace `tracking.example.com` in the intent filter, app's host allowlist, and provisioning setup. On a device, check OS association for the signed app, then open a real Klaviyo tracking link with the app stopped and while it is running. If the link opens in the browser, check the domain association first. If the app opens but does not navigate, check the host filter, resolver result, and destination handler.
