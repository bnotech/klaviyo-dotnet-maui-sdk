#!/usr/bin/env bash
set -euo pipefail

app="$1"
rid="$2"
app_group="$3"
name=Klaviyo.Maui.Sample.NotificationService
appex="$app/PlugIns/$name.appex"

fail() {
    printf 'Notification service bundle: %s\n' "$1" >&2
    exit 1
}

value() { plutil -extract "$2" raw -o - "$1/Info.plist"; }

case "$rid" in
    iossimulator-*) platform=IOSSIMULATOR ;;
    ios-*) platform=IOS ;;
    *) fail "unexpected runtime identifier $rid" ;;
esac
arch="${rid##*-}"
if [[ "$arch" == x64 ]]; then arch=x86_64; fi

[[ -d "$appex" && "$(find "$app/PlugIns" -maxdepth 1 -name '*.appex' -type d | wc -l | tr -d ' ')" == 1 ]] ||
    fail "expected exactly one PlugIns/$name.appex"
[[ "$(value "$appex" NSExtension.NSExtensionPointIdentifier)" == com.apple.usernotifications.service ]] ||
    fail "wrong extension point"
[[ "$(value "$appex" NSExtension.NSExtensionPrincipalClass)" == NotificationService ]] ||
    fail "wrong principal class"
[[ "$(value "$appex" CFBundlePackageType)" == 'XPC!' ]] || fail "wrong package type"
[[ "$(value "$appex" CFBundleIdentifier)" == "$(value "$app" CFBundleIdentifier).NotificationService" ]] ||
    fail "extension identifier is not the expected child of the app identifier"
for key in CFBundleShortVersionString CFBundleVersion; do
    host_value="$(value "$app" "$key")"
    extension_value="$(value "$appex" "$key")"
    [[ -n "$host_value" && "$host_value" == "$extension_value" ]] || fail "$key differs from the host"
done
for bundle in "$app" "$appex"; do
    [[ "$(value "$bundle" klaviyo_app_group)" == "$app_group" ]] || fail "wrong App Group: $bundle"
done
privacy="$appex/PrivacyInfo.xcprivacy"
[[ "$(plutil -extract NSPrivacyAccessedAPITypes.0.NSPrivacyAccessedAPIType raw -o - "$privacy")" == NSPrivacyAccessedAPICategoryUserDefaults &&
   "$(plutil -extract NSPrivacyAccessedAPITypes.0.NSPrivacyAccessedAPITypeReasons.0 raw -o - "$privacy")" == 1C8F.1 ]] ||
    fail "missing App Group UserDefaults privacy reason"

host="$app/$(value "$app" CFBundleExecutable)"
[[ "$(value "$appex" CFBundleExecutable)" == "$name" ]] || fail "wrong extension executable name"
binary="$appex/$name"
for executable in "$host" "$binary"; do
    [[ "$(lipo -archs "$executable")" == "$arch" ]] || fail "unexpected architectures: $executable"
    xcrun vtool -show-build "$executable" | grep -E "platform[[:space:]]+$platform$" >/dev/null ||
        fail "wrong Mach-O platform: $executable"
done

objc="$(otool -ov "$binary")"
grep -E '[[:space:]]NotificationService$' <<< "$objc" >/dev/null || fail "registered principal class not found"
grep -E '[[:space:]]KlaviyoMauiNotificationServiceBridge$' <<< "$objc" >/dev/null || fail "native wrapper class not found"
for selector in didReceiveNotificationRequest:withContentHandler: serviceExtensionTimeWillExpire; do
    grep -E "[[:space:]]$selector$" <<< "$objc" >/dev/null || fail "registered selector not found: $selector"
done
# ld does not set MH_APP_EXTENSION_SAFE on MH_EXECUTE. The extension is linked
# in app-extension mode and uses a static wrapper; only the simulator ships .NET runtime dylibs.
links="$(otool -L "$binary" | awk 'NR > 1 { print $1 }')"
while IFS= read -r link; do
    case "$link" in
        /System/Library/Frameworks/*|/usr/lib/*) ;;
        @executable_path/libSystem.Native.dylib|@executable_path/libSystem.*.Native*.dylib|@executable_path/libmono-component-*.dylib|@executable_path/libmonosgen-2.0.dylib|@executable_path/libxamarin-dotnet.dylib)
            [[ "$platform" == IOSSIMULATOR && -f "$appex/${link#@executable_path/}" ]] ||
                fail "unexpected or missing simulator runtime dependency: $link"
            ;;
        *) fail "unexpected dynamic dependency: $link" ;;
    esac
done <<< "$links"
[[ -f "$appex/Klaviyo.Maui.NotificationService.iOS.dll" ]] || fail "managed extension binding is missing"
[[ -z "$(find "$appex" -name 'Klaviyo.Maui.Binding.iOS.dll' -o -name 'Klaviyo.Maui.Core.dll' -o -name 'Klaviyo.Maui.dll')" ]] ||
    fail "extension contains a host SDK assembly"
[[ -z "$(find "$app" -path "$app/PlugIns" -prune -o -name 'Klaviyo.Maui.NotificationService.iOS.dll' -print)" ]] ||
    fail "host contains the extension-only managed binding"
host_objc="$(otool -ov "$host")"
if grep -F 'KlaviyoMauiNotificationServiceBridge' <<< "$host_objc" >/dev/null; then
    fail "host contains the extension-only native bridge"
fi
printf 'Verified Release notification service bundle for %s: %s\n' "$rid" "$appex"
