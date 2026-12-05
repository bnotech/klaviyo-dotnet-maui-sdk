import subprocess
import sys
import unittest
from pathlib import Path

VERIFIER = Path(__file__).resolve().parents[1] / "verify-geofencing-manifest.py"


class GeofencingManifestTests(unittest.TestCase):
    def test_malformed_xml_reports_a_parse_error_without_traceback(self):
        result = subprocess.run(
            [sys.executable, str(VERIFIER)], input="<manifest>", capture_output=True, text=True,
        )
        self.assertEqual(result.returncode, 1)
        self.assertTrue(result.stderr.startswith("manifest is not well-formed XML: "), result.stderr)
        self.assertNotIn("Traceback", result.stderr)
