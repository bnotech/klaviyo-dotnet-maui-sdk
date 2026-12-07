import json
import runpy
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
INVENTORY = ROOT / "docs/compatibility/klaviyo-5.6.0-android-4.6.0.json"


class CoverageTests(unittest.TestCase):
    def setUp(self):
        self.verify = runpy.run_path(str(ROOT / "eng/verify-coverage.py"))["verify"]
        self.rows = json.loads(INVENTORY.read_text())

    def test_required_modules_and_host_paths(self):
        self.assertEqual([], self.verify(self.rows))
        for surface in ("push.manual", "push.automatic", "push.notification-extension", "push.fcm-coexistence",
                        "application.early-lifecycle"):
            with self.subTest(surface=surface):
                reduced = [r for r in self.rows if r["nativeSurface"] != surface]
                self.assertTrue(any(surface in e for e in self.verify(reduced)))
        for module in ("KlaviyoSwift", "KlaviyoForms", "KlaviyoLocation", "KlaviyoSwiftExtension",
                       "analytics", "push-fcm", "forms", "location"):
            with self.subTest(module=module):
                self.assertTrue(any(module in e for e in self.verify(
                    [r for r in self.rows if r["module"] != module])))

    def test_rejects_duplicate_wrong_pin_and_unsubstantiated_verification(self):
        row = dict(self.rows[0], upstreamRef="https://github.com/klaviyo/klaviyo-swift-sdk/blob/main/README.md",
                   status="verified", mauiSurface=None, evidence=[])
        errors = self.verify([*self.rows, row])
        for problem in ("duplicate", "pinned", "evidence"):
            self.assertTrue(any(problem in e for e in errors), errors)

    def test_geofencing_requires_platform_specific_surfaces(self):
        for platform, surface in (
                ("ios", "KlaviyoSDK.registerGeofencing()"),
                ("ios", "KlaviyoSDK.unregisterGeofencing()"),
                ("ios", "KlaviyoSDK.getCurrentGeofences()"),
                ("ios", "geofencing.early-launch"),
                ("ios", "geofencing.location-authorization"),
                ("ios", "geofencing.plist-usage-descriptions-and-background-modes"),
                ("android", "registerGeofencing()"),
                ("android", "unregisterGeofencing()"),
                ("android", "geofencing.runtime-permissions"),
                ("android", "geofencing.account-and-module"),
                ("android", "geofencing.reboot-opt-in")):
            with self.subTest(platform=platform, surface=surface):
                reduced = [r for r in self.rows if (r["platform"], r["nativeSurface"]) != (platform, surface)]
                self.assertTrue(any(e.startswith(platform + "/") and surface in e for e in self.verify(reduced)))

    def test_strict_gate_names_unverified_rows(self):
        self.assertTrue(any("push.notification-extension" in e for e in self.verify(self.rows, True)))

    def test_notification_service_requires_implemented_receive_and_expiry(self):
        for surface in ("KlaviyoExtensionSDK.handleNotificationServiceDidReceivedRequest(...)",
                        "KlaviyoExtensionSDK.handleNotificationServiceExtensionTimeWillExpireRequest(...)"):
            with self.subTest(surface=surface):
                planned = [dict(row, status="planned") if row["nativeSurface"] == surface else row
                           for row in self.rows]
                self.assertTrue(any(surface in error for error in self.verify(planned)))
                self.assertTrue(any(surface in error for error in self.verify(
                    [row for row in self.rows if row["nativeSurface"] != surface])))
