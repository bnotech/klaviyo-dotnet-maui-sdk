import argparse
import json
from pathlib import Path

BASELINES = {
    "ios": ("klaviyo-swift-sdk", "5.6.0", "fcd017e47b37c4d07c9b2a55075bea08cf789fa3"),
    "android": ("klaviyo-android-sdk", "4.6.0", "ec8792e6903fff0da4b274a70d128cfa7f62a8ce"),
}
MODULES = {
    "ios": {"KlaviyoSwift", "KlaviyoForms", "KlaviyoLocation", "KlaviyoSwiftExtension"},
    "android": {"analytics", "push-fcm", "forms", "location"},
}
HOST_PATHS = {
    ("android", "analytics", "application.early-lifecycle"),
    ("ios", "KlaviyoSwift", "push.manual"),
    ("ios", "KlaviyoSwift", "push.automatic"),
    ("ios", "KlaviyoSwiftExtension", "push.notification-extension"),
    ("android", "push-fcm", "push.manual"),
    ("android", "push-fcm", "push.automatic"),
    ("android", "push-fcm", "push.fcm-coexistence"),
    ("ios", "KlaviyoForms", "forms.targeting-and-setup"),
    ("ios", "KlaviyoForms", "forms.personalized-authentication"),
    ("android", "forms", "forms.targeting-and-setup"),
    ("android", "forms", "forms.personalized-authentication"),
    ("android", "forms", "forms.webview-compatibility"),
    ("ios", "KlaviyoLocation", "geofencing.plist-usage-descriptions-and-background-modes"),
    ("ios", "KlaviyoLocation", "geofencing.location-authorization"),
    ("ios", "KlaviyoLocation", "geofencing.early-launch"),
    ("android", "location", "geofencing.runtime-permissions"),
    ("android", "location", "geofencing.account-and-module"),
    ("android", "location", "geofencing.reboot-opt-in"),
}
GEOFENCING_APIS = {
    ("ios", "KlaviyoLocation", "KlaviyoSDK.registerGeofencing()"),
    ("ios", "KlaviyoLocation", "KlaviyoSDK.unregisterGeofencing()"),
    ("ios", "KlaviyoLocation", "KlaviyoSDK.getCurrentGeofences()"),
    ("android", "location", "registerGeofencing()"),
    ("android", "location", "unregisterGeofencing()"),
}
NOTIFICATION_SERVICE_APIS = {
    ("ios", "KlaviyoSwiftExtension", f"KlaviyoExtensionSDK.{method}(...)")
    for method in ("handleNotificationServiceDidReceivedRequest",
                   "handleNotificationServiceExtensionTimeWillExpireRequest")
}
FIELDS = {"platform", "version", "module", "upstreamRef", "nativeSurface", "kind",
          "status", "mauiSurface", "evidence"}


def nonblank(value):
    return isinstance(value, str) and bool(value.strip())


def verify(rows: list[dict], require_verified: bool = False) -> list[str]:
    if not isinstance(rows, list):
        return ["inventory must be an array"]
    errors, seen, modules, host_paths, apis, implemented_apis = [], set(), set(), set(), set(), set()
    for i, row in enumerate(rows, 1):
        if not isinstance(row, dict) or not FIELDS <= row.keys():
            errors.append(f"row {i}: missing fields")
            continue
        platform, module, surface = (row[k] for k in ("platform", "module", "nativeSurface"))
        if not all(map(nonblank, (platform, module, surface))) or module not in MODULES.get(platform, ()):
            errors.append(f"row {i}: invalid platform, module or surface")
            continue
        key = (platform, module, surface)
        name = "/".join(key)
        if key in seen:
            errors.append(f"{name}: duplicate")
        seen.add(key)
        modules.add((platform, module))
        repo, version, revision = BASELINES[platform]
        prefix = f"https://github.com/klaviyo/{repo}/blob/{revision}/"
        ref = row["upstreamRef"]
        if row["version"] != version or not nonblank(ref) or not ref.startswith(prefix) or ref == prefix:
            errors.append(f"{name}: expected pinned source reference")
        if row["kind"] not in ("api", "host-setup"):
            errors.append(f"{name}: invalid kind")
        elif row["kind"] == "host-setup":
            host_paths.add(key)
        else:
            apis.add(key)
        status = row["status"]
        if row["kind"] == "api" and status in ("implemented", "verified"):
            implemented_apis.add(key)
        evidence = row["evidence"]
        if not isinstance(evidence, list) or not all(map(nonblank, evidence)):
            errors.append(f"{name}: invalid evidence")
        if status not in ("planned", "implemented", "verified"):
            errors.append(f"{name}: invalid status")
        elif status == "verified" and (not nonblank(row["mauiSurface"]) or not evidence):
            errors.append(f"{name}: verified entries require a MAUI mapping and evidence")
        if require_verified and status != "verified":
            errors.append(f"{name}: {status}, not verified")
    for platform, expected in MODULES.items():
        for module in sorted(expected):
            if (platform, module) not in modules:
                errors.append(f"{platform}/{module}: missing module")
    for key in sorted(HOST_PATHS - host_paths):
        errors.append(f"{'/'.join(key)}: missing host setup")
    for key in sorted(GEOFENCING_APIS - apis):
        errors.append(f"{'/'.join(key)}: missing API")
    for key in sorted(NOTIFICATION_SERVICE_APIS - implemented_apis):
        errors.append(f"{'/'.join(key)}: required notification service API is missing or not implemented")
    return errors


def main():
    parser = argparse.ArgumentParser(description="Check Klaviyo upstream coverage")
    parser.add_argument("--require-verified", action="store_true")
    args = parser.parse_args()
    path = Path(__file__).resolve().parents[1] / "docs/compatibility/klaviyo-5.6.0-android-4.6.0.json"
    rows = json.loads(path.read_text(encoding="utf-8"))
    errors = verify(rows, args.require_verified)
    if errors:
        parser.exit(1, "\n".join(errors) + "\n")
    print(f"Coverage inventory valid ({len(rows)} entries)")


if __name__ == "__main__":
    main()
