"""Summarize and compare Unity Addressables buildlayout.json and StreamingAssets against the 200 MiB AAB budget."""
from __future__ import annotations

import argparse
from collections import defaultdict
import json
from pathlib import Path
import sys
from typing import Any

AAB_BUDGET_BYTES = 200 * 1024 * 1024
BUILD_TARGET_NAMES = {
    5: "StandaloneWindows",
    13: "Android",
    19: "StandaloneWindows64",
    2: "StandaloneOSX",
    9: "iOS",
}


def format_mib(num_bytes: int) -> str:
    """Format byte size in MiB with 2 decimal places."""
    return f"{num_bytes / (1024 * 1024):.2f} MiB"


def _asset_size(asset_data: dict[str, Any]) -> int:
    total = 0
    for obj in asset_data.get("Objects", []) or []:
        total += int(obj.get("SerializedSize", 0) or 0)
        total += int(obj.get("StreamedSize", 0) or 0)
    return total


def _asset_extension_group(asset_path: str) -> str:
    if not asset_path:
        return "(no-path)"
    suffix = Path(asset_path).suffix.lower()
    if suffix in {".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".exr"}:
        return "Texture"
    if suffix in {".fbx", ".obj", ".blend"}:
        return "Model/Animation"
    if suffix in {".shader", ".shadergraph", ".cginc", ".hlsl"}:
        return "Shader"
    if suffix in {".mat", ".physicmaterial"}:
        return "Material"
    if suffix == ".prefab":
        return "Prefab"
    if suffix == ".asset":
        return "ScriptableObject/Asset"
    if suffix in {".ttf", ".otf"}:
        return "Font"
    if suffix in {".wav", ".mp3", ".ogg", ".acb"}:
        return "Audio"
    return suffix or "(none)"


def parse_build_layout(layout_path: Path) -> dict[str, Any]:
    """Parse an Addressables 2.x buildlayout.json (SerializeReference RefIds format)."""
    raw = json.loads(layout_path.read_text(encoding="utf-8-sig"))
    refs_list = (raw.get("references") or {}).get("RefIds") or []
    refs: dict[int, dict[str, Any]] = {
        int(item["rid"]): item for item in refs_list if isinstance(item, dict) and "rid" in item
    }

    def resolve(ref_obj: Any) -> tuple[str, dict[str, Any]] | tuple[None, None]:
        if isinstance(ref_obj, dict) and "rid" in ref_obj:
            entry = refs.get(int(ref_obj["rid"]))
            if entry:
                return ((entry.get("type") or {}).get("class") or ""), (entry.get("data") or {})
        return None, None

    guid_to_path: dict[str, str] = {}
    for entry in refs_list:
        data = entry.get("data") or {}
        guid = data.get("AssetGuid") or data.get("Guid")
        path = data.get("AssetPath")
        if guid and path:
            guid_to_path[guid] = path

    bundles: list[dict[str, Any]] = []
    ext_totals: dict[str, int] = defaultdict(int)
    top_assets: list[dict[str, Any]] = []

    def process_bundle(group_name: str, bundle_ref: dict[str, Any]) -> None:
        _, bdata = resolve(bundle_ref)
        if not bdata:
            return
        file_size = int(bdata.get("FileSize", 0) or 0)
        bundle_name = bdata.get("InternalName") or bdata.get("Name") or "(unknown)"
        compression = bdata.get("Compression") or ""
        explicit_count = int(bdata.get("AssetCount", 0) or 0)
        other_count = 0
        for file_ref in bdata.get("Files") or []:
            _, fdata = resolve(file_ref)
            if not fdata:
                continue
            for list_key, is_explicit in (("Assets", True), ("OtherAssets", False)):
                for asset_ref in fdata.get(list_key) or []:
                    _, adata = resolve(asset_ref)
                    if not adata:
                        continue
                    if not is_explicit:
                        other_count += 1
                    apath = adata.get("AssetPath") or "(unknown)"
                    asize = _asset_size(adata)
                    ext_totals[_asset_extension_group(apath)] += asize
                    top_assets.append({
                        "bundle": bundle_name,
                        "path": apath,
                        "guid": adata.get("AssetGuid") or "",
                        "explicit": is_explicit,
                        "sizeBytes": asize,
                    })
        bundles.append({
            "group": group_name,
            "name": bundle_name,
            "fileSizeBytes": file_size,
            "compression": compression,
            "explicitAssets": explicit_count,
            "dependencyAssets": other_count,
        })

    for group_ref in raw.get("Groups") or []:
        _, gdata = resolve(group_ref)
        if not gdata:
            continue
        gname = gdata.get("Name") or "(unnamed)"
        for b_ref in gdata.get("Bundles") or []:
            process_bundle(gname, b_ref)

    for b_ref in raw.get("BuiltInBundles") or []:
        process_bundle("(BuiltIn)", b_ref)

    duplicates: list[dict[str, Any]] = []
    for dup in raw.get("DuplicatedAssets") or []:
        guid = dup.get("AssetGuid") or ""
        duplicates.append({
            "guid": guid,
            "path": guid_to_path.get(guid, "(unknown)"),
            "objectCount": len(dup.get("DuplicatedObjects") or []),
        })

    bundles.sort(key=lambda b: b["fileSizeBytes"], reverse=True)
    top_assets.sort(key=lambda a: a["sizeBytes"], reverse=True)
    total_bundle_bytes = sum(b["fileSizeBytes"] for b in bundles)
    target_id = raw.get("BuildTarget")
    return {
        "source": str(layout_path.name),
        "buildTarget": BUILD_TARGET_NAMES.get(target_id, str(target_id)),
        "unityVersion": raw.get("UnityVersion") or "",
        "packageVersion": raw.get("PackageVersion") or "",
        "buildStartTime": raw.get("BuildStartTime") or "",
        "totalBundleBytes": total_bundle_bytes,
        "bundles": bundles,
        "extensionTotals": dict(sorted(ext_totals.items(), key=lambda kv: kv[1], reverse=True)),
        "topAssets": top_assets,
        "duplicates": duplicates,
    }


def scan_streaming_assets(streaming_dir: Path | None) -> dict[str, Any]:
    """Scan StreamingAssets excluding .meta files."""
    if not streaming_dir or not streaming_dir.is_dir():
        return {"totalBytes": 0, "files": [], "developCsvBytes": 0}
    files: list[dict[str, Any]] = []
    develop_csv_bytes = 0
    for path in sorted(streaming_dir.rglob("*")):
        if not path.is_file() or path.suffix == ".meta":
            continue
        rel = path.relative_to(streaming_dir).as_posix()
        size = path.stat().st_size
        if rel.startswith("ScenarioAuthoring/develop/"):
            develop_csv_bytes += size
        files.append({"path": rel, "sizeBytes": size})
    files.sort(key=lambda f: f["sizeBytes"], reverse=True)
    return {
        "totalBytes": sum(f["sizeBytes"] for f in files),
        "developCsvBytes": develop_csv_bytes,
        "files": files,
    }


def render_markdown(reports: list[dict[str, Any]], streaming: dict[str, Any], top_n: int = 15) -> str:
    """Render Markdown summary and cross-build comparison."""
    lines: list[str] = ["# Addressables Build Layout・梱包サイズ解析", ""]
    lines.append("## 1. ビルド別サマリー（200 MiB AAB 予算との比較）")
    lines.append("")
    lines.append("| 入力 | Target | Addressables 合計 | StreamingAssets | 合算（コード除く下限） | 200 MiB 予算差 | 重複アセット |")
    lines.append("| --- | --- | ---: | ---: | ---: | ---: | ---: |")
    for rep in reports:
        combined = rep["totalBundleBytes"] + streaming["totalBytes"]
        diff = combined - AAB_BUDGET_BYTES
        diff_label = f"+{format_mib(diff)} 超過" if diff > 0 else f"-{format_mib(-diff)} 余裕"
        lines.append(
            f"| `{rep['source']}` | {rep['buildTarget']} | {format_mib(rep['totalBundleBytes'])} | "
            f"{format_mib(streaming['totalBytes'])} | {format_mib(combined)} | {diff_label} | {len(rep['duplicates'])} 件 |"
        )
    lines.append("")

    for rep in reports:
        lines.append(f"## 2. `{rep['source']}` ({rep['buildTarget']}, Unity {rep['unityVersion']}) の詳細")
        lines.append("")
        lines.append("### バンドル別サイズ")
        lines.append("")
        lines.append("| Group | Bundle | 圧縮 | ファイルサイズ | Explicit | 依存アセット |")
        lines.append("| --- | --- | --- | ---: | ---: | ---: |")
        for bundle in rep["bundles"]:
            lines.append(
                f"| `{bundle['group']}` | `{bundle['name']}` | {bundle['compression']} | "
                f"{format_mib(bundle['fileSizeBytes'])} | {bundle['explicitAssets']} | {bundle['dependencyAssets']} |"
            )
        lines.append("")

        lines.append("### 依存アセット種別ごとの非圧縮サイズ（Serialized + Streamed）")
        lines.append("")
        lines.append("| 種別 | 合計サイズ |")
        lines.append("| --- | ---: |")
        for kind, size in rep["extensionTotals"].items():
            lines.append(f"| {kind} | {format_mib(size)} |")
        lines.append("")

        lines.append(f"### 容量上位アセット TOP {top_n}（非圧縮ベース）")
        lines.append("")
        lines.append("| アセットパス | 区分 | バンドル | サイズ |")
        lines.append("| --- | --- | --- | ---: |")
        for item in rep["topAssets"][:top_n]:
            kind_label = "Explicit" if item["explicit"] else "Dependency"
            lines.append(f"| `{item['path']}` | {kind_label} | `{item['bundle']}` | {format_mib(item['sizeBytes'])} |")
        lines.append("")

        if rep["duplicates"]:
            lines.append("### 重複梱包アセット（DuplicatedAssets）")
            lines.append("")
            for dup in rep["duplicates"]:
                lines.append(f"- `{dup['path']}` (`{dup['guid']}`, オブジェクト数: {dup['objectCount']})")
            lines.append("")

    if streaming["files"]:
        lines.append("## 3. StreamingAssets 内訳（上位 10 件）")
        lines.append("")
        lines.append(f"- 合計: {format_mib(streaming['totalBytes'])}（うち `ScenarioAuthoring/develop/`: {format_mib(streaming['developCsvBytes'])}）")
        lines.append("")
        lines.append("| 相対パス | サイズ |")
        lines.append("| --- | ---: |")
        for item in streaming["files"][:10]:
            lines.append(f"| `{item['path']}` | {format_mib(item['sizeBytes'])} |")
        lines.append("")

    return "\n".join(lines)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Analyze and compare Addressables buildlayout.json files.")
    parser.add_argument("layouts", nargs="+", type=Path, help="One or more buildlayout.json files")
    parser.add_argument("--streaming-assets", type=Path, default=None, help="Path to Assets/StreamingAssets")
    parser.add_argument("--top", type=int, default=15, help="Number of top assets to display")
    parser.add_argument("--output", type=Path, default=None, help="Optional Markdown output path")
    args = parser.parse_args(argv)

    reports = [parse_build_layout(p) for p in args.layouts]
    streaming = scan_streaming_assets(args.streaming_assets)
    md = render_markdown(reports, streaming, top_n=args.top)
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(md, encoding="utf-8")
    else:
        print(md)
    return 0


if __name__ == "__main__":
    sys.exit(main())
