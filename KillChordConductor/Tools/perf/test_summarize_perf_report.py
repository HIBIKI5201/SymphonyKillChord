"""Unit tests for summarize_perf_report.py."""
from __future__ import annotations

import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
import summarize_perf_report as spr


class SummarizePerfReportTests(unittest.TestCase):
    def test_render_perf_markdown(self) -> None:
        sample = {
            "scenario": "NormalBattle",
            "durationSeconds": 60.0,
            "averageFps": 59.4,
            "gcAllocPerFrameKbAvg": 1.25,
            "sceneLoadSeconds": 1.85,
            "device": {
                "deviceModel": "Pixel 6a",
                "operatingSystem": "Android 14",
                "qualityLevel": "Medium",
                "screenWidth": 2400,
                "screenHeight": 1080,
            },
            "frameTimeMs": {"avg": 16.8, "p50": 16.6, "p95": 18.2, "p99": 22.4, "max": 31.0},
            "memoryMb": {"totalUsedPeakMb": 512.5},
        }
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "perf.json"
            path.write_text(json.dumps(sample), encoding="utf-8")
            rep = spr.load_perf_report(path)
            md = spr.render_perf_markdown([rep])
            self.assertIn("NormalBattle", md)
            self.assertIn("Pixel 6a", md)
            self.assertIn("22.40", md)


if __name__ == "__main__":
    unittest.main()
