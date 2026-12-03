#!/usr/bin/env bash
set -euo pipefail

package="$1"
id="$2"
version="$3"
config="$4"
download="$5"

if dotnet nuget push "$package" --configfile "$config" --source github --api-key "$GH_PACKAGES_TOKEN"; then
    exit 0
fi

lower_id="$(printf '%s' "$id" | tr '[:upper:]' '[:lower:]')"
dotnet package download "$id@$version" --prerelease --configfile "$config" --output "$download"
if ! cmp -s "$package" "$download/$lower_id/$version/$lower_id.$version.nupkg"; then
    printf 'Registry package %s@%s differs from the checked artifact; stopping publication.\n' "$id" "$version" >&2
    exit 1
fi
printf 'Registry package %s@%s already matches the checked artifact.\n' "$id" "$version"
