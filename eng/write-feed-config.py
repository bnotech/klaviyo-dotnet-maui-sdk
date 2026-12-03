#!/usr/bin/env python3
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

feed, output = (Path(arg) for arg in sys.argv[1:])
config = ET.Element("configuration")
sources = ET.SubElement(config, "packageSources")
ET.SubElement(sources, "clear")
ET.SubElement(sources, "add", key="staged", value=str(feed.resolve(strict=True)))
ET.SubElement(sources, "add", key="nuget.org", value="https://api.nuget.org/v3/index.json")
mapping = ET.SubElement(config, "packageSourceMapping")
ET.SubElement(mapping, "clear")
ET.SubElement(ET.SubElement(mapping, "packageSource", key="staged"), "package", pattern="Klaviyo.Maui*")
ET.SubElement(ET.SubElement(mapping, "packageSource", key="nuget.org"), "package", pattern="*")
ET.ElementTree(config).write(output, encoding="utf-8", xml_declaration=True)
