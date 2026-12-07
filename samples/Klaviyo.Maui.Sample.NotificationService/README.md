# C# iOS notification service extension

Add this optional extension to a .NET MAUI 10 iOS app to use Klaviyo rich push. The app still references `Klaviyo.Maui`; the extension alone uses `Klaviyo.Maui.NotificationService.iOS`. That package includes the native code for Klaviyo Swift 5.6.0. You do not need Swift source or an Xcode extension project. You do need the matching .NET iOS workload and Xcode toolchain.

1. Add a sibling `net10.0-ios` library project with `IsAppExtension=true` and `SupportedOSPlatformVersion=15.0` or higher. Copy the [C# entry point](NotificationService.cs) and the [extension manifest](Info.plist). The `[Register("NotificationService")]` name must match `NSExtensionPrincipalClass`. Give the extension its own child bundle ID, such as `com.example.app.NotificationService`, and match the host's marketing and build versions.
2. Reference the extension package at the exact version used by the host's `Klaviyo.Maui` package. Replace the example version with one available in your feed. `PrivateAssets="all"` keeps the binding out of the host restore graph, and `Publish="true"` keeps it in the extension bundle.

   ```xml
   <PackageReference Include="Klaviyo.Maui.NotificationService.iOS"
                     Version="[0.1.0-pre001]" PrivateAssets="all" Publish="true" />
   ```

   With central package management, put the exact version in a `PackageVersion` instead and leave the other reference metadata in the extension project. Follow the [sample project](Klaviyo.Maui.Sample.NotificationService.csproj) to use the static registrar in Release, pass `-fapplication-extension` to the native linker, and include [`PrivacyInfo.xcprivacy`](PrivacyInfo.xcprivacy) as a `BundleResource` in the extension. If the extension already has a privacy manifest, merge the `1C8F.1` reason for App Group `UserDefaults` rather than replacing it.
3. Reference the extension project in the host's iOS build. Do not set `ReferenceOutputAssembly="false"`; .NET for iOS uses this reference to build and embed the `.appex`.

   ```xml
   <ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios'">
     <ProjectReference Include="../MyNotificationService/MyNotificationService.csproj"
                       IsAppExtension="true" />
   </ItemGroup>
   ```

4. Enable the same App Group on both App IDs and in both provisioning profiles. Put its identifier in both projects' `klaviyo_app_group` manifest entry and in the `com.apple.security.application-groups` entitlement. You can set them directly in the app and extension plists or use the sample's shared [`KlaviyoAppGroup.targets`](KlaviyoAppGroup.targets). Use the same Apple team, with separate signing profiles for the app and extension. The host needs Push Notifications and the correct `aps-environment` entitlement for the profile. Build or archive the host through .NET tooling for the device.
5. Verify `PlugIns/<extension>.appex` in the final `.app`. Inspect both signatures and embedded profiles, confirm matching App Group entitlements, and send Klaviyo alerts with `mutable-content: 1` on a provisioned device. Check reachable media, slow or unavailable media, dynamic actions, badge updates and an unrelated alert. The SDK uses independent fallback content with the computed badge on expiry; a late media callback cannot deliver a second time.

Use one notification service extension for the app. If you already have one, use this base class only if that extension can delegate its entry point to Klaviyo; this package does not compose another provider's service lifecycle. The [Swift template](../iOSNotificationServiceExtension/README.md) remains available as an alternative, not a second extension to embed.

## Build the sample

From the repository root, `bash eng/verify-package.sh ios-extension` builds the opt-in Release host for the simulator from a fresh local NuGet feed, not from binding projects. Prefix the command with `KLAVIYO_IOS_RID=ios-arm64` to check the device slice with signing disabled. Both commands verify the package graph and bundle, not Apple provisioning or APNs delivery. Open `consumer/Klaviyo.Maui.Sample.csproj` in the printed workspace to inspect the fixture. The sample opts in with `KlaviyoEnableNotificationServiceExtension=true` and its `KlaviyoAppGroup` property supplies both projects' group.

For a signed device build, configure a bundle ID pair and `KlaviyoAppGroup` that your team owns. Select the app and extension profiles independently with `KlaviyoHostCodesignProvision` and `KlaviyoExtensionCodesignProvision`, and select the matching signing identity. Use the appropriate host APNs entitlement and build the host with `RuntimeIdentifier=ios-arm64` and `ArchiveOnBuild=true`. Do not commit provisioning credentials or test payloads.
