#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
if [[ $# != 2 ]]; then
    printf 'Usage: %s vMAJOR.MINOR.PATCH[-preNNN] NEW_FEED_DIRECTORY\n' "$0" >&2
    exit 2
fi

version="$(python3 eng/release-packages.py version -- "$1")"
if ! mkdir -- "$2"; then
    printf 'Choose a new feed directory; the pack step never reuses or overwrites an existing feed.\n' >&2
    exit 1
fi
feed="$(cd "$2" && pwd)"
work="$(mktemp -d "${TMPDIR:-/tmp}/klaviyo-pack.XXXXXXXX")"

for project in Klaviyo.Maui.Core Klaviyo.Maui.Binding.iOS Klaviyo.Maui.Binding.Android Klaviyo.Maui.NotificationService.iOS; do
    dotnet pack "src/$project" -c Release -o "$feed" "-p:Version=$version"
done

export NUGET_PACKAGES="$work/packages"
python3 eng/write-feed-config.py "$feed" "$work/NuGet.Config"
dotnet restore src/Klaviyo.Maui --configfile "$work/NuGet.Config" \
    -p:Configuration=Release "-p:Version=$version" -p:KlaviyoPackRelease=true
dotnet pack src/Klaviyo.Maui -c Release --no-restore -o "$feed" \
    "-p:Version=$version" -p:KlaviyoPackRelease=true
python3 eng/release-packages.py inspect "$feed" "$version"
