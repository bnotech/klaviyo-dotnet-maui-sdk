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
    *) printf 'Usage: %s ios|android\n' "$0" >&2; exit 2 ;;
esac

tfm="net10.0-$platform"
out="$(mktemp -d "${TMPDIR:-/tmp}/klaviyo-$platform.XXXXXXXX")"
feed="$out/feed"
consumer="$out/consumer"
mkdir -p "$feed" "$consumer"
printf 'Package smoke workspace: %s\n' "$out"

dotnet pack "src/Klaviyo.Maui.Binding.$binding" -c Release -o "$feed"
dotnet pack src/Klaviyo.Maui.Core -c Release -o "$feed"
dotnet pack src/Klaviyo.Maui -c Release -o "$feed" -p:KlaviyoTargetFramework="$tfm"

cp -R samples/Klaviyo.Maui.Sample/. "$consumer"
rm -rf "$out/consumer/bin" "$out/consumer/obj"
cp Directory.Packages.props global.json "$consumer"
cat > "$consumer/NuGet.Config" <<'XML'
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="../feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Klaviyo.Maui*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
cd "$consumer"
export NUGET_PACKAGES="$out/packages"
dotnet restore -p:Configuration=Release -p:KlaviyoTargetFramework="$tfm" ${rid:+"$rid"}
python3 - "$binding" <<'PY'
import json
import sys
from pathlib import Path

assets = json.loads(Path("obj/project.assets.json").read_text())
libraries = assets["libraries"]
if any(v["type"] == "project" for v in libraries.values()):
    sys.exit("Consumer unexpectedly resolved a source project")
for name in ("Klaviyo.Maui", "Klaviyo.Maui.Core", f"Klaviyo.Maui.Binding.{sys.argv[1]}"):
    if not any(k.split("/")[0] == name and v["type"] == "package" for k, v in libraries.items()):
        sys.exit(f"Consumer did not resolve {name} as a package")
PY
dotnet build -c Release --no-restore -p:KlaviyoTargetFramework="$tfm" ${rid:+"$rid"}
if [[ "$platform" == ios ]]; then
    app="$(find bin/Release -type d -name 'Klaviyo.Maui.Sample.app' -print -quit)"
    otool -L "$app/Klaviyo.Maui.Sample" |
        grep -F '@rpath/KlaviyoInterop.framework/KlaviyoInterop'
    test -f "$app/Frameworks/KlaviyoInterop.framework/PrivacyInfo.xcprivacy"
fi
printf 'Release package consumer built: %s/bin/Release\n' "$consumer"
