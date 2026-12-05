"""Symphony Kill Chord 公式 Slidev テンプレートから新規発表資料フォルダを生成する。

使い方:
    python Docs/Presentations/slidev/init_deck.py ^
      --dir "C:/path/to/my-deck" ^
      --title "発表タイトル" ^
      --subtitle "サブタイトル" ^
      --event "イベント名" ^
      --speaker "発表者名" ^
      --export-name "発表資料_2026"
"""
import argparse
import os
import shutil
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
TEMPLATE_DIR = os.path.join(SCRIPT_DIR, "template")
GITIGNORE_SRC = os.path.join(SCRIPT_DIR, ".gitignore")


def copy_fonts_if_available(dst_fonts: str, extra_font_dir: str = ""):
    """ローカル環境から BIZ UDPGothic フォントを探して public/fonts/ へコピーする。"""
    os.makedirs(dst_fonts, exist_ok=True)
    target_names = ("BIZUDPGothic-Regular.ttf", "BIZUDPGothic-Bold.ttf")
    search_dirs = []
    if extra_font_dir:
        search_dirs.append(extra_font_dir)
    if os.environ.get("SKC_FONT_DIR"):
        search_dirs.append(os.environ["SKC_FONT_DIR"])
    search_dirs.extend([
        os.path.join(SCRIPT_DIR, "..", "assets", "fonts"),
        r"C:\Sinfonia Studio\SymphonyKillChord\G-Lab成果発表\slidev\public\fonts",
        r"C:\Sinfonia Studio\SymphonyKillChord\審査会\slidev\public\fonts",
        r"C:\Windows\Fonts",
    ])

    copied = []
    for fn in target_names:
        for d in search_dirs:
            cand = os.path.join(d, fn)
            if os.path.isfile(cand):
                shutil.copy2(cand, os.path.join(dst_fonts, fn))
                copied.append(fn)
                break
    return copied


def main():
    parser = argparse.ArgumentParser(description="SKC Slidev テンプレートから新規発表資料フォルダを生成する")
    parser.add_argument("--dir", required=True, help="生成先ディレクトリ")
    parser.add_argument("--title", default="発表タイトルをここに入力", help="発表タイトル")
    parser.add_argument("--subtitle", default="サブタイトル・キャッチコピー", help="サブタイトル")
    parser.add_argument("--event", default="発表イベント名", help="表紙のイベントチップ名")
    parser.add_argument("--speaker", default="役職・発表者名", help="発表者名")
    parser.add_argument("--export-name", default="SKC_Presentation", help="PDF / PPTX 出力ベース名")
    parser.add_argument("--font-dir", default="", help="BIZUDPGothic-*.ttf の格納フォルダ（任意）")
    parser.add_argument("--force", action="store_true", help="既存ディレクトリへの上書きを許可")
    args = parser.parse_args()

    dst = os.path.abspath(args.dir)
    if os.path.exists(dst) and os.listdir(dst) and not args.force:
        print(f"ERROR: 生成先ディレクトリが空ではありません: {dst} (--force で上書き可能)", file=sys.stderr)
        sys.exit(1)

    os.makedirs(dst, exist_ok=True)

    # 1) テンプレートをコピー
    for root, _, files in os.walk(TEMPLATE_DIR):
        rel = os.path.relpath(root, TEMPLATE_DIR)
        out_dir = dst if rel == "." else os.path.join(dst, rel)
        os.makedirs(out_dir, exist_ok=True)
        for fn in files:
            if fn == ".gitkeep":
                continue
            shutil.copy2(os.path.join(root, fn), os.path.join(out_dir, fn))

    if os.path.isfile(GITIGNORE_SRC):
        shutil.copy2(GITIGNORE_SRC, os.path.join(dst, ".gitignore"))

    # 2) slides.md のプレースホルダーを置換
    slides_p = os.path.join(dst, "slides.md")
    text = open(slides_p, encoding="utf-8").read()
    for k, v in {
        "__TITLE__": args.title,
        "__SUBTITLE__": args.subtitle,
        "__EVENT__": args.event,
        "__SPEAKER__": args.speaker,
        "__EXPORT_NAME__": args.export_name,
    }.items():
        text = text.replace(k, v)
    open(slides_p, "w", encoding="utf-8").write(text)

    # 3) フォント配置
    fonts = copy_fonts_if_available(os.path.join(dst, "public", "fonts"), args.font_dir)

    print(f"Created SKC Slidev deck at: {dst}")
    if fonts:
        print(f"  Fonts copied: {', '.join(fonts)}")
    else:
        print("  Fonts: 未コピー（Google Fonts から BIZUDPGothic-Regular.ttf / Bold.ttf を取得し public/fonts/ へ配置してください）")
    print("\nNext steps:")
    print(f'  cd "{dst}"')
    print("  npm install")
    print("  python tools/gif/make_gifs_sample.py   # サンプルGIFを使う場合")
    print("  npx slidev                             # http://localhost:3030 （発表者画面: /presenter）")
    print("  python tools/build_all.py              # Web / PDF / ワンタイムPPTX / ループPPTX を一括生成")


if __name__ == "__main__":
    main()
