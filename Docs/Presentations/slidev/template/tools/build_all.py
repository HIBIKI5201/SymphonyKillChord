"""Slidev デッキの一気通貫ビルド CLI。

1コマンドで以下を順番に実行する:
  1. 台本抽出 (export_notes.py)
  2. 台本ペース検算 (check_script.py)
  3. 静的 Web ビルド (npx slidev build)
  4. PDF 書き出し (npx slidev export --wait-until load --timeout 90000 --wait 1200)
  5. 全スライド PNG 書き出し (同上 --format png)
  6. Playwright 座標・背景パッチ計測 (measure_media.mjs)
  7. PPTX 生成 (build_pptx.py --mode once / --mode loop)

使い方:
    python tools/build_all.py
    python tools/build_all.py --slides slides_with_origin.md --suffix origin --base-name "発表資料_派生版"
"""
import argparse
import os
import re
import shutil
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))


def run(cmd, cwd):
    print(f"\n>>> {' '.join(cmd)}")
    r = subprocess.run(cmd, cwd=cwd, shell=(os.name == "nt"))
    if r.returncode != 0:
        print(f"FAILED (exit={r.returncode}): {' '.join(cmd)}", file=sys.stderr)
        sys.exit(r.returncode)


def detect_export_name(slides_path: str, fallback: str) -> str:
    txt = open(slides_path, encoding="utf-8").read()
    m = re.search(r'exportFilename:\s*"([^"]+)"', txt)
    return m.group(1) if m else fallback


def main():
    parser = argparse.ArgumentParser(description="Slidev デッキの Web・PDF・両PPTX を一括生成する")
    parser.add_argument("--slides", default="slides.md", help="入力 Slidev Markdown")
    parser.add_argument("--suffix", default="", help="派生版サフィックス（例: origin）")
    parser.add_argument("--base-name", default="", help="PDF/PPTX 出力ベース名（省略時は exportFilename）")
    parser.add_argument("--wait", type=int, default=1200, help="slidev export の待機ミリ秒（アニメ完了待ち）")
    parser.add_argument("--skip-measure", action="store_true", help="座標計測を省略（スライド枚数・配置が不変のとき）")
    parser.add_argument("--pptx-modes", default="once,loop", help="生成する PPTX モード（カンマ区切り: once,loop）")
    args = parser.parse_args()

    slides_abs = os.path.join(ROOT, args.slides)
    if not os.path.exists(slides_abs):
        print(f"ERROR: {slides_abs} が見つかりません", file=sys.stderr)
        sys.exit(1)

    base = args.base_name or detect_export_name(slides_abs, os.path.splitext(os.path.basename(args.slides))[0])
    notes_file = f"notes_{args.suffix}.json" if args.suffix else "notes.json"
    dist_dir = f"dist_{args.suffix}" if args.suffix else "dist"
    audit_dir = os.path.join("docs", args.suffix, "audit_slides") if args.suffix else os.path.join("docs", "audit_slides")
    pdf_out = f"{base}.pdf"

    py = sys.executable
    run([py, "tools/export_notes.py", args.slides, notes_file], ROOT)
    run([py, "tools/check_script.py", args.slides], ROOT)
    run(["npx", "slidev", "build", args.slides, "--base", "./", "--out", dist_dir], ROOT)
    run([
        "npx", "slidev", "export", args.slides,
        "--wait-until", "load", "--timeout", "90000", "--wait", str(args.wait),
        "--output", pdf_out,
    ], ROOT)

    audit_abs = os.path.join(ROOT, audit_dir)
    if os.path.exists(audit_abs):
        shutil.rmtree(audit_abs)
    os.makedirs(audit_abs, exist_ok=True)
    run([
        "npx", "slidev", "export", args.slides,
        "--wait-until", "load", "--timeout", "90000", "--wait", str(args.wait),
        "--format", "png", "--output", audit_dir,
    ], ROOT)

    if not args.skip_measure:
        m_cmd = ["node", "tools/measure_media.mjs"]
        if args.suffix:
            m_cmd += ["--suffix", args.suffix]
        run(m_cmd, ROOT)

    modes = [m.strip() for m in args.pptx_modes.split(",") if m.strip()]
    for mode in modes:
        out_pptx = f"{base}_ワンタイムGIF.pptx" if mode == "once" else f"{base}.pptx"
        p_cmd = [py, "tools/build_pptx.py", "--slides", args.slides, "--mode", mode, "--out", out_pptx]
        if args.suffix:
            p_cmd += ["--suffix", args.suffix]
        run(p_cmd, ROOT)

    print("\nALL DONE:")
    print(f"  Web : {os.path.join(ROOT, dist_dir)}")
    print(f"  PDF : {os.path.join(ROOT, pdf_out)}")
    for mode in modes:
        out_pptx = f"{base}_ワンタイムGIF.pptx" if mode == "once" else f"{base}.pptx"
        print(f"  PPTX ({mode:4s}): {os.path.join(ROOT, out_pptx)}")


if __name__ == "__main__":
    main()
