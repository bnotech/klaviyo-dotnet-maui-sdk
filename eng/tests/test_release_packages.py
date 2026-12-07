import base64
import hashlib
import io
import json
import os
import plistlib
import re
import subprocess
import tempfile
import unittest
import zipfile
from pathlib import Path

ENG = Path(__file__).resolve().parents[1]
PUBLISH_WORKFLOW = ENG.parent / ".github" / "workflows" / "publish.yml"
EXTENSION = "Klaviyo.Maui.NotificationService.iOS"


class ReleaseTests(unittest.TestCase):
    def run_release(self, *args):
        return subprocess.run(
            ["python3", str(ENG / "release-packages.py"), *args],
            capture_output=True, text=True,
        )

    def test_publish_downloads_the_staged_artifact_directly_into_feed(self):
        workflow = PUBLISH_WORKFLOW.read_text(encoding="utf-8")
        # Check the download step's inputs without running Actions or contacting a registry.
        step = re.search(
            r"(?m)^( +)- uses: actions/download-artifact@\S+[^\n]*\n"
            r"((?:\1 +[^\n]+\n)+)",
            workflow,
        )
        self.assertIsNotNone(step, "Missing release artifact download step")
        inputs = step.group(2)
        self.assertRegex(inputs, r"(?m)^ +artifact-ids: \$\{\{ needs\.stage\.outputs\.artifact-id \}\}$")
        self.assertRegex(inputs, r"(?m)^ +path: feed$")
        self.assertRegex(
            inputs, r"(?m)^ +merge-multiple: true(?: +#[^\n]*)?$",
            "An artifact-ID download must extract into feed, not feed/<artifact-name>",
        )

    def test_packing_refuses_existing_feed_without_touching_its_contents(self):
        with tempfile.TemporaryDirectory() as directory:
            feed = Path(directory)
            existing = feed / "existing.nupkg"
            existing.write_bytes(b"previous run")
            result = subprocess.run(
                ["bash", str(ENG / "pack-release.sh"), "v0.2.0-pre001", str(feed)],
                capture_output=True, text=True,
            )
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("Choose a new feed directory", result.stderr)
            self.assertEqual(list(feed.iterdir()), [existing])
            self.assertEqual(existing.read_bytes(), b"previous run")

    def test_tag_requires_a_complete_canonical_version(self):
        for tag in ("v0.2.0", "v0.2.0-pre001", "v11.12.13-pre999"):
            with self.subTest(tag=tag):
                result = self.run_release("version", tag)
                self.assertEqual(result.returncode, 0, result.stderr)
                self.assertEqual(result.stdout.strip(), tag[1:])
        for tag in ("v0.2.0-pre01", "v0.2.0-pre0001", "v0.2.0-rc001",
                    "v0.2.0-extra", "v0.2.0\n", "v00.2.0", "v0.2.0+build",
                    "v2147483648.2.0", "refs/tags/v0.2.0"):
            with self.subTest(tag=tag):
                result = self.run_release("version", tag)
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(result.stdout, "")

    def test_package_graph_requires_both_platforms_and_exact_companions(self):
        version = "0.2.0-pre001"
        with tempfile.TemporaryDirectory() as directory:
            feed = Path(directory)
            for package in ("Core", "Binding.iOS", "Binding.Android"):
                self.write_package(feed, f"Klaviyo.Maui.{package}", version)
            for mistake in (None, "range", "binding", "missing-tfm", "version", "extra", "facade-extension",
                            "missing-extension", "extension-version", "extension-tfm",
                            "extension-managed", "extension-native", "extension-host-dependency"):
                with self.subTest(mistake=mistake):
                    extension = None
                    if mistake != "missing-extension":
                        extension = self.write_extension_package(feed, version, mistake)
                    groups = []
                    libs = []
                    for tfm, binding in (("net10.0-ios27.2", "iOS"), ("net10.0-android36.0", "Android")):
                        if mistake == "missing-tfm" and binding == "iOS":
                            continue
                        libs.append(f"lib/{tfm}/Klaviyo.Maui.dll")
                        actual_binding = "Android" if mistake == "binding" else binding
                        dependency_version = version if mistake == "range" else f"[{version}]"
                        extension_dependency = (f'<dependency id="{EXTENSION}" version="[{version}]" />'
                                                if mistake == "facade-extension" else "")
                        groups.append(f"""<group targetFramework="{tfm}">
                          <dependency id="Klaviyo.Maui.Core" version="{dependency_version}" />
                          <dependency id="Klaviyo.Maui.Binding.{actual_binding}" version="[{version}]" />
                          {extension_dependency}
                        </group>""")
                    facade = self.write_package(
                        feed, "Klaviyo.Maui", "0.3.0" if mistake == "version" else version,
                        f"<dependencies>{''.join(groups)}</dependencies>", libs,
                    )
                    extra = self.write_package(feed, "Unrelated", version) if mistake == "extra" else None
                    result = self.run_release("inspect", directory, version)
                    if mistake is None:
                        self.assertEqual(result.returncode, 0, result.stderr)
                    else:
                        self.assertNotEqual(result.returncode, 0)
                    facade.unlink()
                    if extension:
                        extension.unlink()
                    if extra:
                        extra.unlink()

    def test_extension_consumer_requires_exact_staged_package_without_source_projects(self):
        version = "0.2.0-pre001"
        with tempfile.TemporaryDirectory() as directory:
            feed = Path(directory)
            package = self.write_extension_package(feed, version, None)
            assets = feed / "project.assets.json"
            digest = base64.b64encode(hashlib.sha512(package.read_bytes()).digest()).decode()
            for mistake in (None, "hash", "project", "range", "host"):
                with self.subTest(mistake=mistake):
                    libraries = {f"{EXTENSION}/{version}": {
                        "type": "package", "sha512": "wrong" if mistake == "hash" else digest,
                    }}
                    if mistake == "project":
                        libraries["Some.Project/1.0.0"] = {"type": "project"}
                    if mistake == "host":
                        libraries[f"Klaviyo.Maui/{version}"] = {"type": "package"}
                    assets.write_text(json.dumps({
                        "libraries": libraries,
                        "project": {"frameworks": {"net10.0-ios26.0": {"dependencies": {
                            EXTENSION: {"version": f"[{version}, )" if mistake == "range"
                                        else f"[{version}, {version}]"},
                        }}}},
                    }))
                    result = self.run_release("extension-consumer", str(assets), directory, version)
                    self.assertEqual(result.returncode == 0, mistake is None, result.stderr)

    @classmethod
    def write_extension_package(cls, feed, version, mistake):
        native_name = "KlaviyoNotificationServiceInterop"
        framework = f"{native_name}.framework"
        root = f"{native_name}iOS.xcframework"
        tfm = "net10.0-android36.0" if mistake == "extension-tfm" else "net10.0-ios27.2"
        group = (f'<dependency id="Klaviyo.Maui.Binding.iOS" version="[{version}]" />'
                 if mistake == "extension-host-dependency" else "")
        managed = f"lib/{tfm}/{EXTENSION}.dll"
        package = cls.write_package(
            feed, EXTENSION, "0.3.0" if mistake == "extension-version" else version,
            f'<dependencies><group targetFramework="{tfm}">{group}</group></dependencies>',
            () if mistake == "extension-managed" else (managed,),
        )
        native = io.BytesIO()
        libraries = [
            {"LibraryIdentifier": "ios-arm64", "LibraryPath": framework,
             "SupportedArchitectures": ["arm64"], "SupportedPlatform": "ios"},
            {"LibraryIdentifier": "ios-arm64_x86_64-simulator", "LibraryPath": framework,
             "SupportedArchitectures": ["arm64", "x86_64"], "SupportedPlatform": "ios",
             "SupportedPlatformVariant": "simulator"},
        ]
        with zipfile.ZipFile(native, "w") as archive:
            archive.writestr(f"{root}/Info.plist", plistlib.dumps({"AvailableLibraries": libraries}))
            for library in libraries:
                archive.writestr(f"{root}/{library['LibraryIdentifier']}/{framework}/{native_name}", b"fixture")
        if mistake != "extension-native":
            with zipfile.ZipFile(package, "a") as archive:
                archive.writestr(f"lib/{tfm}/{EXTENSION}.resources.zip", native.getvalue())
        return package

    def test_retry_ignores_only_byte_identical_packages(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            staged = root / "Klaviyo.Maui.Core.0.2.0.nupkg"
            staged.write_bytes(b"staged package")
            remote = root / "download" / "klaviyo.maui.core" / "0.2.0" / "klaviyo.maui.core.0.2.0.nupkg"
            remote.parent.mkdir(parents=True)
            dotnet = root / "dotnet"
            dotnet.write_text('#!/bin/sh\n[ "$1 $2" = "package download" ]\n')
            dotnet.chmod(0o700)
            for content in (b"staged package", b"earlier build"):
                with self.subTest(content=content):
                    remote.write_bytes(content)
                    result = subprocess.run(
                        ["bash", str(ENG / "push-release-package.sh"), str(staged), "Klaviyo.Maui.Core",
                         "0.2.0", "NuGet.Config", str(root / "download")],
                        env={**os.environ, "PATH": f"{root}{os.pathsep}{os.environ['PATH']}", "GH_PACKAGES_TOKEN": "fixture"},
                        capture_output=True, text=True,
                    )
                    self.assertEqual(result.returncode == 0, content == b"staged package", result.stderr)

    @staticmethod
    def write_package(feed, name, version, details="", files=()):
        package = feed / f"{name}.{version}.nupkg"
        with zipfile.ZipFile(package, "w") as archive:
            archive.writestr(f"{name}.nuspec", f"""<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
              <metadata><id>{name}</id><version>{version}</version>{details}</metadata></package>""")
            for file in files:
                archive.writestr(file, b"fixture")
        return package
