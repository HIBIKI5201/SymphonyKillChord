"""Summarize DevicePerformanceBenchmarkLogger JSON outputs into a Markdown comparison table."""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import sys
from typing import Any


def load_perf_report(path: Path) -> dict[str, Any]:
    """Load one JSON report produced by DevicePerformanceBenchmarkLogger."""
    return json.loads(path.read_text(encoding="utf-8-sig"))


def render_perf_markdown(reports: list[dict[str, Any]]) -> str:
    """Render Markdown comparison table across device performance benchmark reports."""
    lines: list[str] = ["# 実機性能ベンチマーク計測サマリー（#2100）", ""]
    if not reports:
        lines.append("計測 JSON が見つかりませんでした。")
        return "\n".join(lines)

    lines.append(
        "| シナリオ | 端末 / OS | 品質 | 解像度 | 秒 | 平均FPS | Frame ms (avg / p50 / p95 / p99 / max) | Peak Mem (MB) | GC Alloc/f (KB) | Load (s) |"
    )
    lines.append("| --- | --- | --- | --- | ---: | ---: | --- | ---: | ---: | ---: |")
    for rep in reports:
        dev = rep.get("device") or {}
        ft = rep.get("frameTimeMs") or {}
        mem = rep.get("memoryMb") or {}
        device_label = f"{dev.get('deviceModel', '?')} ({dev.get('operatingSystem', '?')})"
        res_label = f"{dev.get('screenWidth', 0)}x{dev.get('screenHeight', 0)}"
        ft_label = (
            f"{ft.get('avg', 0):.2f} / {ft.get('p50', 0):.2f} / "
            f"{ft.get('p95', 0):.2f} / {ft.get('p99', 0):.2f} / {ft.get('max', 0):.2f}"
        )
        lines.append(
            f"| `{rep.get('scenario', '')}` | {device_label} | {dev.get('qualityLevel', '')} | {res_label} | "
            f"{rep.get('durationSeconds', 0):.1f} | {rep.get('averageFps', 0):.1f} | {ft_label} | "
            f"{mem.get('totalUsedPeakMb', 0):.1f} | {rep.get('gcAllocPerFrameKbAvg', 0):.2f} | {rep.get('sceneLoadSeconds', 0):.2f} |"
        )
    lines.append("")
    return "\n".join(lines)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Summarize DevicePerformanceBenchmarkLogger JSON reports.")
    parser.add_argument("reports", nargs="+", type=Path, help="Perf JSON files")
    parser.add_argument("--output", type=Path, default=None, help="Optional Markdown output path")
    args = parser.parse_args(argv)

    loaded = [load_perf_report(p) for p in args.reports]
    md = render_perf_markdown(loaded)
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(md, encoding="utf-8")
    else:
        print(md)
    return 0


if __name__ == "__main__":
    sys.exit(main())
