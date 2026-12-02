"""新規動画プロジェクトの雛形（project.json / script.txt / make_assets.py / assets/）を生成する。

使い方:
    python Docs/Movies/tools/init_project.py training-06-combo-hud --title "Symphony Kill Chord 新規メンバー研修 第6章 1つの機能を縦に追う: コンボHUD" --chapter "第6章 コンボHUD" --notion-page-id <PAGE_ID> --fetch-notion-gifs
"""
import argparse
import json
import os
import re
import subprocess
import sys
import tempfile
import urllib.parse
import urllib.request

from movie_common import MOVIES_ROOT, PROJECTS_DIR
from slide_kit import ACCENTS

KEBAB_RE = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")
GIF_URL_RE = re.compile(r"!\[[^\]]*\]\((https://[^)\s]+\.gif[^)\s]*)\)", re.IGNORECASE)
REPO_ROOT = os.path.abspath(os.path.join(MOVIES_ROOT, "..", ".."))


def infer_chapter_label(title):
    """YouTube タイトルからスライド右上の短い章ラベルを推定する。"""
    prefix = "Symphony Kill Chord 新規メンバー研修 "
    if title.startswith(prefix):
        return title[len(prefix):].strip()
    return title.strip()


def fetch_notion_gifs(page_id, assets_dir):
    """NotionMarkdownWriter.exe でページを取得し、添付 GIF を assets_dir に保存する。"""
    writer = os.path.join(REPO_ROOT, "SinfoniaOperator", "NotionMarkdownWriter.exe")
    if not os.path.exists(writer):
        raise FileNotFoundError(f"NotionMarkdownWriter.exe が見つかりません: {writer}")

    saved = []
    with tempfile.TemporaryDirectory() as tmp:
        md_path = os.path.join(tmp, "page.md")
        subprocess.run([writer, "pull", page_id, "--out", md_path], cwd=REPO_ROOT, check=True)
        with open(md_path, encoding="utf-8") as f:
            content = f.read()
        for url in GIF_URL_RE.findall(content):
            raw_name = urllib.parse.unquote(url.split("?")[0].rsplit("/", 1)[-1])
            fname = os.path.basename(raw_name) or f"image_{len(saved) + 1}.gif"
            dst = os.path.join(assets_dir, fname)
            req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
            with urllib.request.urlopen(req, timeout=30) as resp:
                data = resp.read()
            with open(dst, "wb") as out_f:
                out_f.write(data)
            saved.append(dst)
    return saved


def build_make_assets_source(chapter_label, accent):
    tools_abs = os.path.dirname(os.path.abspath(__file__))
    return f'''"""動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if not os.path.exists(os.path.join(TOOLS, "slide_kit.py")):
    TOOLS = {tools_abs!r}
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck

deck = SlideDeck(OUT, {chapter_label!r}, accent=ACCENTS[{accent!r}], strict=True)

deck.title_slide("title.png", {chapter_label!r}, "ここにサブタイトルを入れる")

deck.bullets_slide(
    "overview.png",
    "この章のポイント",
    [
        ("ポイント1", "説明文をここに入れます"),
        ("ポイント2", "説明文をここに入れます"),
        ("ポイント3", "説明文をここに入れます"),
    ],
    footer="専門用語の読みは tools/glossary.json で自動変換されます",
)

deck.compare_slide(
    "summary.png",
    "まとめ と 演習",
    {{"title": "この章のまとめ", "lines": ["まとめ項目1", "まとめ項目2"], "color": ACCENTS[{accent!r}], "bg": (235, 242, 252)}},
    {{"title": "✍ 演習", "lines": ["演習内容1", "演習内容2"], "color": COLORS["PU"], "bg": (253, 240, 232)}},
)

deck.credit_slide()
deck.verify_all()
'''


def build_script_source(title, chapter_label):
    return f"""# {title} 動画台本（ずんだもん＋四国めたん）
# 書式: 「キャラ名: セリフ」、[画像: ファイル名]、[間: 秒]、# はコメント。
# 共通用語（MonoBehaviour, Domain 等）の読みは tools/glossary.json から自動適用されます。
# 個別の読みを上書きしたい場合だけ {{表示|読み}} を書いてください。

[画像: title.png]
四国めたん: 新規メンバー向けの研修、{chapter_label}よ。
ずんだもん: 今回は何を学ぶのだ？

[画像: overview.png]
四国めたん: ここに本編の解説を入れるわ。
ずんだもん: なるほどなのだ！

[画像: summary.png]
四国めたん: まとめと演習を確認してね。
[間: 0.4]
ずんだもん: 演習もやってみるのだ！

[画像: credit.png]
四国めたん: 最後まで見てくれてありがとう。
"""


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("name", help="英小文字のケバブケース（例: training-06-combo-hud）")
    ap.add_argument("--title", required=True, help="YouTube 動画タイトル")
    ap.add_argument("--chapter", help="スライド右上の章ラベル（省略時は --title から推定）")
    ap.add_argument("--description", help="YouTube 説明文（省略時は標準テンプレート）")
    ap.add_argument("--notion-page-id", default="", help="紐付ける Notion ページ ID")
    ap.add_argument("--accent", choices=sorted(ACCENTS), default="blue", help="アクセントカラー")
    ap.add_argument("--fetch-notion-gifs", action="store_true", help="Notion ページの添付 GIF を assets/ に保存する")
    ap.add_argument("--out-root", default=PROJECTS_DIR, help="プロジェクト生成先ルート（既定: Docs/Movies/projects）")
    ap.add_argument("--force", action="store_true", help="既存ディレクトリの上書きを許可")
    args = ap.parse_args()

    if not KEBAB_RE.match(args.name):
        raise SystemExit(f"プロジェクト名は英小文字ケバブケースにしてください: {args.name}")

    proj_dir = os.path.join(args.out_root, args.name)
    if os.path.exists(proj_dir) and not args.force:
        raise SystemExit(f"すでに存在します（上書きするには --force）: {proj_dir}")

    assets_dir = os.path.join(proj_dir, "assets")
    os.makedirs(assets_dir, exist_ok=True)
    chapter_label = args.chapter or infer_chapter_label(args.title)
    description = args.description or (
        f"{chapter_label} について解説します。\n\n"
        "VOICEVOX:ずんだもん\n"
        "VOICEVOX:四国めたん"
    )

    meta = {
        "title": args.title,
        "description": description,
        "tags": ["Unity", "C#", "研修"],
        "privacy": "unlisted",
    }
    if args.notion_page_id:
        meta["notion_page_id"] = args.notion_page_id

    with open(os.path.join(proj_dir, "project.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(meta, f, ensure_ascii=False, indent=2)
        f.write("\n")

    with open(os.path.join(proj_dir, "make_assets.py"), "w", encoding="utf-8", newline="\n") as f:
        f.write(build_make_assets_source(chapter_label, args.accent))

    with open(os.path.join(proj_dir, "script.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write(build_script_source(args.title, chapter_label))

    if args.fetch_notion_gifs:
        if not args.notion_page_id:
            raise SystemExit("--fetch-notion-gifs には --notion-page-id が必要です")
        gifs = fetch_notion_gifs(args.notion_page_id, assets_dir)
        print(f"Notion GIF 取得: {len(gifs)} 件 -> {gifs}")

    print(f"雛形を作成しました: {proj_dir}")


if __name__ == "__main__":
    main()
