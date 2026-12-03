#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."
test_binary="$(mktemp "${TMPDIR:-/tmp}/klaviyo-notification-test.XXXXXXXX")"
trap 'rm -f "$test_binary"' EXIT
xcrun swiftc -parse-as-library samples/iOSNotificationServiceExtension/CompleteNotificationOnce.swift \
    eng/tests/SwiftNotificationCompletionTests.swift -o "$test_binary"
"$test_binary"
