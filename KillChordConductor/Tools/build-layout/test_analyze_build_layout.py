"""Unit tests for analyze_build_layout.py."""
from __future__ import annotations

import json
from pathlib import Path
import tempfile
import unittest

import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
import analyze_build_layout as abl


class AnalyzeBuildLayoutTests(unittest.TestCase):
    def test_parse_and_render_with_duplicates_and_streaming(self) -> None:
        sample = {
            "BuildTarget": 13,
            "UnityVersion": "6000.3.10f1",
            "PackageVersion": "2.9.1",
            "BuildStartTime": "2026-11-30T07:06:00Z",
            "Groups": [{"rid": 1}],
            "BuiltInBundles": [],
            "DuplicatedAssets": [
                {"AssetGuid": "dup-guid-1", "DuplicatedObjects": [{"LocalIdentifierInFile": 1}]}
            ],
            "references": {
                "RefIds": [
                    {
                        "rid": 1,
                        "type": {"class": "BuildLayout/Group"},
                        "data": {"Name": "GameData.Shared", "Bundles": [{"rid": 2}]},
                    },
                    {
                        "rid": 2,
                        "type": {"class": "BuildLayout/Bundle"},
                        "data": {
                            "InternalName": "shared_bundle",
                            "FileSize": 150 * 1024 * 1024,
                            "Compression": "Lz4HC",
                            "AssetCount": 1,
                            "Files": [{"rid": 3}],
                        },
                    },
                    {
                        "rid": 3,
                        "type": {"class": "BuildLayout/File"},
                        "data": {"Assets": [{"rid": 4}], "OtherAssets": [{"rid": 5}]},
                    },
                    {
                        "rid": 4,
                        "type": {"class": "BuildLayout/ExplicitAsset"},
                        "data": {
                            "AssetGuid": "exp-guid-1",
                            "AssetPath": "Assets/Level/Data/Master/Skill.asset",
                            "Objects": [{"SerializedSize": 1024, "StreamedSize": 0}],
                        },
                    },
                    {
                        "rid": 5,
                        "type": {"class": "BuildLayout/DataFromOtherAsset"},
                        "data": {
                            "AssetGuid": "dup-guid-1",
                            "AssetPath": "Assets/Arts/Textures/Hero.png",
                            "Objects": [{"SerializedSize": 512, "StreamedSize": 1024 * 1024}],
                        },
                    },
                ]
            },
        }
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            layout_path = root / "buildlayout_android.json"
            layout_path.write_text(json.dumps(sample), encoding="utf-8")
            streaming_dir = root / "StreamingAssets"
            (streaming_dir / "Title").mkdir(parents=True)
            (streaming_dir / "Title" / "PV.mp4").write_bytes(b"0" * (60 * 1024 * 1024))
            (streaming_dir / "Title" / "PV.mp4.meta").write_text("guid: x", encoding="utf-8")

            parsed = abl.parse_build_layout(layout_path)
            self.assertEqual(parsed["buildTarget"], "Android")
            self.assertEqual(parsed["bundles"][0]["name"], "shared_bundle")
            self.assertEqual(parsed["duplicates"][0]["path"], "Assets/Arts/Textures/Hero.png")

            streaming = abl.scan_streaming_assets(streaming_dir)
            self.assertEqual(streaming["totalBytes"], 60 * 1024 * 1024)

            md = abl.render_markdown([parsed], streaming, top_n=5)
            self.assertIn("超過", md)
            self.assertIn("Assets/Arts/Textures/Hero.png", md)


if __name__ == "__main__":
    unittest.main()
