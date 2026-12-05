import sys
import xml.etree.ElementTree as ET


def main():
    try:
        manifest = ET.parse(sys.stdin).getroot()
    except ET.ParseError as error:
        sys.exit(f"manifest is not well-formed XML: {error}")
    android = "{http://schemas.android.com/apk/res/android}"
    name = f"{android}name"
    permission_prefix = "android.permission."
    class_prefix = "com.klaviyo.location."
    permissions = {element.get(name) for element in manifest.findall("uses-permission")}
    errors = []
    for permission in ("ACCESS_FINE_LOCATION", "ACCESS_COARSE_LOCATION", "ACCESS_BACKGROUND_LOCATION"):
        if permission_prefix + permission not in permissions:
            errors.append(f"missing {permission} in merged sample manifest")

    def component(kind, class_name):
        return next((element for element in manifest.findall(f"application/{kind}")
                     if element.get(name) == class_prefix + class_name), None)

    for kind, class_name in (("provider", "LocationInitProvider"), ("receiver", "KlaviyoGeofenceReceiver")):
        element = component(kind, class_name)
        if (element is None or element.get(f"{android}exported") != "false"
                or element.get(f"{android}enabled") == "false"):
            errors.append(f"expected enabled, non-exported {class_name}")
    boot = component("receiver", "KlaviyoLocationBootReceiver")
    if boot is not None and boot.get(f"{android}enabled") != "false":
        errors.append("KlaviyoLocationBootReceiver must not restore geofences at boot")
    if errors:
        sys.exit("\n".join(errors))


if __name__ == "__main__":
    main()
