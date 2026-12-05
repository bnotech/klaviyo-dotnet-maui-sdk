#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
case "${1:-}" in
    ios)
        platform=ios
        binding=iOS
        case "$(uname -m)" in
            arm64) default_rid=iossimulator-arm64 ;;
            *) default_rid=iossimulator-x64 ;;
        esac
        rid="-p:RuntimeIdentifier=${KLAVIYO_IOS_RID:-$default_rid}"
        ;;
    android) platform=android; binding=Android; rid= ;;
    *) printf 'Usage: %s ios|android [STAGED_FEED RELEASE_TAG]\n' "$0" >&2; exit 2 ;;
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
fi
args+=("-p:KlaviyoConsumerVersion=$version")
if [[ -n "$rid" ]]; then args+=("$rid"); fi

sample=samples/Klaviyo.Maui.Sample
cp "$sample/Klaviyo.Maui.Sample.csproj" "$sample/"*.cs "$consumer"
cp -R "$sample/Platforms" "$consumer"
cp Directory.Packages.props global.json "$consumer"
python3 eng/write-feed-config.py "$feed" "$consumer/NuGet.Config"
cd "$consumer"
export NUGET_PACKAGES="$out/packages"
dotnet restore --configfile NuGet.Config -p:Configuration=Release "${args[@]}"
python3 "$root/eng/release-packages.py" consumer obj/project.assets.json "$feed" "$platform" "$version"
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
