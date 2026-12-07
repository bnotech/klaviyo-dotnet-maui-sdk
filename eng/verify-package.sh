#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
extension=false
case "${1:-}" in
    ios|ios-extension)
        platform=ios
        binding=iOS
        if [[ "$1" == ios-extension ]]; then extension=true; fi
        case "$(uname -m)" in
            arm64) default_rid=iossimulator-arm64 ;;
            *) default_rid=iossimulator-x64 ;;
        esac
        rid="-p:RuntimeIdentifier=${KLAVIYO_IOS_RID:-$default_rid}"
        ;;
    android) platform=android; binding=Android; rid= ;;
    *) printf 'Usage: %s ios|ios-extension|android [STAGED_FEED RELEASE_TAG]\n' "$0" >&2; exit 2 ;;
esac

tfm="net10.0-$platform"
out="$(mktemp -d "${TMPDIR:-/tmp}/klaviyo-$platform.XXXXXXXX")"
consumer="$out/consumer"
mkdir "$consumer"
printf 'Package smoke workspace: %s\n' "$out"

args=("-p:KlaviyoTargetFramework=$tfm")
if [[ $# == 3 ]]; then
    feed="$(cd "$2" && pwd)"
    version="$(python3 eng/release-packages.py version -- "$3")"
    python3 eng/release-packages.py inspect "$feed" "$version"
else
    [[ $# == 1 ]] || { printf 'Pass both staged feed and release tag.\n' >&2; exit 2; }
    feed="$out/feed"
    version=0.1.0-alpha.1
    mkdir "$feed"
    dotnet pack "src/Klaviyo.Maui.Binding.$binding" -c Release -o "$feed"
    dotnet pack src/Klaviyo.Maui.Core -c Release -o "$feed"
    dotnet pack src/Klaviyo.Maui -c Release -o "$feed" "${args[@]}"
    if $extension; then
        dotnet pack src/Klaviyo.Maui.NotificationService.iOS -c Release -o "$feed"
    fi
fi
args+=("-p:KlaviyoConsumerVersion=$version")
if [[ -n "$rid" ]]; then args+=("$rid"); fi

sample=samples/Klaviyo.Maui.Sample
cp "$sample/Klaviyo.Maui.Sample.csproj" "$sample/"*.cs "$consumer"
cp -R "$sample/Platforms" "$consumer"
cp Directory.Packages.props global.json "$consumer"
if $extension; then
    extension_name=Klaviyo.Maui.Sample.NotificationService
    mkdir "$out/$extension_name"
    cp "samples/$extension_name/"{*.csproj,*.cs,Info.plist,PrivacyInfo.xcprivacy,KlaviyoAppGroup.targets} "$out/$extension_name"
    args+=("-p:KlaviyoEnableNotificationServiceExtension=true")
    if [[ "${KLAVIYO_IOS_RID:-$default_rid}" == ios-arm64 ]]; then
        args+=("-p:EnableCodeSigning=false")
    fi
    if [[ -n "${KLAVIYO_APP_GROUP:-}" ]]; then
        args+=("-p:KlaviyoAppGroup=$KLAVIYO_APP_GROUP")
    fi
fi
python3 eng/write-feed-config.py "$feed" "$consumer/NuGet.Config"
cd "$consumer"
export NUGET_PACKAGES="$out/packages"
dotnet restore --configfile NuGet.Config -p:Configuration=Release "${args[@]}"
consumer_check=(python3 "$root/eng/release-packages.py" consumer obj/project.assets.json "$feed" "$platform" "$version")
if $extension; then consumer_check+=(--with-notification-service); fi
"${consumer_check[@]}"
if $extension; then
    python3 "$root/eng/release-packages.py" extension-consumer \
        "$out/$extension_name/obj/project.assets.json" "$feed" "$version"
fi
dotnet build -c Release --no-restore "${args[@]}"
if [[ "$platform" == ios ]]; then
    app="$(find bin/Release -type d -name 'Klaviyo.Maui.Sample.app' -print -quit)"
    otool -L "$app/Klaviyo.Maui.Sample" |
        grep -F '@rpath/KlaviyoInterop.framework/KlaviyoInterop'
    test -f "$app/Frameworks/KlaviyoInterop.framework/PrivacyInfo.xcprivacy"
    test -f "$app/Frameworks/KlaviyoInterop.framework/klaviyo-swift-sdk_KlaviyoForms.bundle/InAppFormsTemplate.html"
    for key in NSLocationWhenInUseUsageDescription NSLocationAlwaysAndWhenInUseUsageDescription NSLocationAlwaysUsageDescription; do
        test -n "$(plutil -extract "$key" raw -o - "$app/Info.plist")"
    done
    if $extension; then
        bash "$root/eng/verify-notification-extension-bundle.sh" "$app" "${KLAVIYO_IOS_RID:-$default_rid}" "${KLAVIYO_APP_GROUP:-group.com.bnotech.klaviyo.sample}"
    elif [[ -n "$(find "$app" \( -name 'Klaviyo.Maui.Sample.NotificationService.appex' -o -name '*KlaviyoNotificationServiceInterop*' -o -name 'Klaviyo.Maui.NotificationService.iOS.dll' \) -print -quit)" ]]; then
        printf 'The default iOS app unexpectedly includes notification service assets.\n' >&2
        exit 1
    fi
else
    apk="$(find bin/Release -type f -name '*-Signed.apk' -print -quit)"
    test -n "$apk"
    unzip -p "$apk" assets/InAppFormsTemplate.html >/dev/null
    unzip -p "$apk" assets/klaviyo-js-bridge.js >/dev/null
    sdk="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-}}"
    analyzer="$sdk/cmdline-tools/latest/bin/apkanalyzer"
    if [[ ! -x "$analyzer" ]]; then
        analyzer="$(command -v apkanalyzer)" || {
            printf 'Android SDK command-line tools (apkanalyzer) are required to inspect the APK manifest.\n' >&2
            exit 1
        }
    fi
    "$analyzer" manifest print "$apk" | python3 "$root/eng/verify-geofencing-manifest.py"
fi
printf 'Release package consumer built: %s/bin/Release\n' "$consumer"
