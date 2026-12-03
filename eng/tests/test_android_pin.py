import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path


class AndroidPinTests(unittest.TestCase):
    def run_maven_restore(self, catalog):
        source = Path(__file__).resolve().parents[2] / "native/android/KlaviyoNative.props"
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            shutil.copyfile(source, root / source.name)
            (root / "gradle").mkdir()
            (root / "gradle/libs.versions.toml").write_text(catalog, encoding="utf-8")
            project = root / "Pin.proj"
            project.write_text(
                '<Project><Import Project="KlaviyoNative.props" />'
                '<Target Name="_MavenRestore">'
                '<Message Text="Maven pin: $(KlaviyoAndroidVersion)" Importance="high" />'
                "</Target></Project>",
                encoding="utf-8",
            )
            return subprocess.run(
                ["dotnet", "msbuild", str(project), "-nologo", "-t:_MavenRestore"],
                capture_output=True,
                text=True,
                check=False,
            )

    def test_missing_pin_fails_before_maven_restore(self):
        result = self.run_maven_restore('[versions]\nkotlin = "1.9.25"\n')
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("libs.versions.toml", result.stdout + result.stderr)
        self.assertNotIn("Maven pin:", result.stdout)

    def test_pin_accepts_horizontal_spacing_and_crlf(self):
        result = self.run_maven_restore('[versions]\r\n klaviyo\t=  "4.6.0" \r\n')
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertIn("Maven pin: 4.6.0", result.stdout)
