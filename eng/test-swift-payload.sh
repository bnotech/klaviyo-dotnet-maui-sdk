#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."
test_binary="$(mktemp "${TMPDIR:-/tmp}/klaviyo-swift-test.XXXXXXXX")"
trap 'rm -f "$test_binary"' EXIT
xcrun swiftc -parse-as-library native/ios/KlaviyoInterop/AnalyticsPayload.swift \
    eng/tests/SwiftAnalyticsPayloadTests.swift -o "$test_binary"
"$test_binary"
