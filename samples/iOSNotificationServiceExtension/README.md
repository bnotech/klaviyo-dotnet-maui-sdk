# Host-embedded iOS Notification Service Extension

For a .NET-built extension project and no Swift edits, use the [C# notification service extension](../Klaviyo.Maui.Sample.NotificationService/README.md) instead. Do not embed both.

This template is a **separate native extension target**, not a source file to compile into the MAUI app. Create a Notification Service Extension in Xcode and add `NotificationService.swift` and `CompleteNotificationOnce.swift` to that target. Add the package `https://github.com/klaviyo/klaviyo-swift-sdk` at **Exact Version 5.6.0**, selecting the `KlaviyoSwiftExtension` product for the extension only. Use the supplied `Info.plist` (`GENERATE_INFOPLIST_FILE=NO`) and `Extension.entitlements`, or merge their entries with the Xcode-generated files.

1. Pick a child bundle identifier such as `com.example.app.NotificationService` and use the same Apple Developer team as the host. Set the extension marketing/build versions to match the host. Use an iOS deployment target compatible with the host.
2. Register the App Group on both App IDs and enable it in **both** targets' entitlements and provisioning profiles. Set `KLAVIYO_APP_GROUP` for the extension and `klaviyo_app_group` in the host's `Info.plist` to the same group (for example `group.com.example.app`). The main app also needs its own Push Notifications capability and APNs profile.
3. Archive or build the extension for the same platform/architecture as the host with its own signing identity/profile as appropriate. For a MAUI host, include the built `.appex` using the iOS `AdditionalAppExtensions` item before building/signing the device app:

   ```xml
   <ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios'">
     <AdditionalAppExtensions Include="path/to/extension-project"
                              BuildOutput="build/Release-iphoneos"
                              Name="NotificationService"
                              CodesignEntitlements="path/to/expanded-device.entitlements" />
   </ItemGroup>
   ```

   Check the final app bundle contains `PlugIns/NotificationService.appex` and verify the host and extension signatures and embedded provisioning profiles. The ordinary local NuGet sample build deliberately has no developer-team provisioning and does not embed an unsigned extension.
4. On a provisioned device send a Klaviyo alert with `mutable-content: 1`. Test a reachable media URL and an unavailable or slow URL. The native SDK prepares attachments, action buttons and badge changes. On expiry the template submits independent fallback content with the computed badge through the native expiry method, and a delayed media callback cannot deliver a second time. Unrelated alerts are passed through unchanged.

For a local test of the completion guard, run `bash eng/test-swift-notification.sh`. It does not test APNs, launch an extension process, or produce a signed app.
