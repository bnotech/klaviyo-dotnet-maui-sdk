#!/usr/bin/env python3
import argparse
import base64
import hashlib
import json
import re
import sys
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

FACADE = "Klaviyo.Maui"
CORE = f"{FACADE}.Core"
BINDINGS = {platform: f"{FACADE}.Binding.{name}"
            for platform, name in (("ios", "iOS"), ("android", "Android"))}
COMPANIONS = {CORE, *BINDINGS.values()}


def version_from_tag(tag):
    match = re.fullmatch(r"v(0|[1-9][0-9]{0,9})\.(0|[1-9][0-9]{0,9})\.(0|[1-9][0-9]{0,9})(?:-pre[0-9]{3})?", tag)
    if not match or any(int(part) > 2147483647 for part in match.groups()):
        raise ValueError(f"Invalid release tag: {tag!r}")
    return tag[1:]


def nuspec(archive):
    name, = (name for name in archive.namelist() if name.endswith(".nuspec") and "/" not in name)
    document = ET.fromstring(archive.read(name))
    for element in document.iter():
        element.tag = element.tag.rsplit("}", 1)[-1]
    return document.find("metadata")


def inspect(feed, version):
    expected = COMPANIONS | {FACADE}
    paths = sorted(feed.glob("*.nupkg"))
    if {path.name for path in paths} != {f"{package}.{version}.nupkg" for package in expected}:
        raise ValueError("The feed must contain exactly four matching Klaviyo release packages")
    for path in paths:
        with zipfile.ZipFile(path) as archive:
            metadata = nuspec(archive)
            package_id = metadata.findtext("id")
            if package_id not in expected or metadata.findtext("version") != version or path.name != f"{package_id}.{version}.nupkg":
                raise ValueError(f"Incorrect identity/version in {path.name}")
            if package_id != FACADE:
                continue
            groups = metadata.findall("dependencies/group")
            if len(groups) != 2 or metadata.findall("dependencies/dependency"):
                raise ValueError("The facade must declare exactly two framework dependency groups")
            remaining = set(BINDINGS)
            for group in groups:
                tfm = group.get("targetFramework", "")
                match = re.fullmatch(r"net10\.0-(ios|android)(?:[0-9]+\.[0-9]+)?", tfm)
                if not match or match[1] not in remaining:
                    raise ValueError(f"Unexpected or duplicate facade TFM: {tfm}")
                remaining.remove(match[1])
                internal = [(dep.get("id"), dep.get("version")) for dep in group.findall("dependency")
                            if dep.get("id", "").lower().startswith(FACADE.lower())]
                exact = f"[{version}]"
                if sorted(internal) != sorted([(CORE, exact), (BINDINGS[match[1]], exact)]):
                    raise ValueError(f"{tfm} requires exact dependencies on Core and its own binding: {internal}")
                if f"lib/{tfm}/{FACADE}.dll" not in archive.namelist():
                    raise ValueError(f"No facade assembly for {tfm}")
    print(f"Verified the four-package NuGet graph at {version}")


def check_consumer(assets_path, feed, platform, version):
    assets = json.loads(assets_path.read_text())
    libraries = assets["libraries"]
    if any(entry["type"] == "project" for entry in libraries.values()):
        raise ValueError("Consumer resolved a source project")
    expected = {f"{name}/{version}" for name in (FACADE, CORE, BINDINGS[platform])}
    actual = {name for name in libraries if name.lower().startswith(FACADE.lower())}
    if actual != expected:
        raise ValueError(f"Consumer resolved {sorted(actual)}, expected {sorted(expected)}")
    for name in expected:
        package, _ = name.split("/")
        digest = hashlib.sha512((feed / f"{package}.{version}.nupkg").read_bytes()).digest()
        if libraries[name]["type"] != "package" or libraries[name]["sha512"] != base64.b64encode(digest).decode():
            raise ValueError(f"Consumer did not restore the staged bytes for {name}")
    for framework in assets["project"]["frameworks"].values():
        direct = {name for name in framework.get("dependencies", {}) if name.lower().startswith(FACADE.lower())}
        if direct != {FACADE}:
            raise ValueError(f"Unexpected direct references: {direct}")
    print(f"Verified {platform} consumer restores only its three staged Klaviyo packages")


def main():
    parser = argparse.ArgumentParser()
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("version").add_argument("tag")
    check = commands.add_parser("inspect")
    check.add_argument("feed", type=Path)
    check.add_argument("version")
    consumer = commands.add_parser("consumer")
    consumer.add_argument("assets", type=Path)
    consumer.add_argument("feed", type=Path)
    consumer.add_argument("platform", choices=BINDINGS)
    consumer.add_argument("version")
    args = parser.parse_args()
    try:
        if args.command == "version":
            print(version_from_tag(args.tag))
        elif args.command == "inspect":
            inspect(args.feed, args.version)
        else:
            check_consumer(args.assets, args.feed, args.platform, args.version)
    except (ValueError, KeyError, OSError, ET.ParseError, zipfile.BadZipFile) as error:
        sys.exit(str(error))


if __name__ == "__main__":
    main()
