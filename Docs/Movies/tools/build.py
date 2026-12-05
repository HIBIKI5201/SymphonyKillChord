"""台本から MP4 まで（必要なら YouTube まで）を1回で行う。

使い方:  python Docs/Movies/tools/build.py <プロジェクト名> [--ymmp] [--upload]
  1. synthesize.py   VOICEVOX で音声を作る（VOICEVOX を起動しておく）
  2. render_video.py MP4 を書き出す
  3. make_ymmp.py    --ymmp のとき、YMM4 で手直しする用の .ymmp も作る
  4. upload_youtube.py --upload のとき、YouTube に上げて URL を project.json に記録する
"""
import argparse
import os
import subprocess
import sys

TOOLS = os.path.dirname(os.path.abspath(__file__))


def run(script, *args):
    subprocess.run([sys.executable, os.path.join(TOOLS, script), *args], check=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("project")
    ap.add_argument("--ymmp", action="store_true")
    ap.add_argument("--upload", action="store_true")
    args = ap.parse_args()
    run("synthesize.py", args.project)
    run("render_video.py", args.project)
    if args.ymmp:
        run("make_ymmp.py", args.project)
    if args.upload:
        run("upload_youtube.py", args.project)


if __name__ == "__main__":
    main()
