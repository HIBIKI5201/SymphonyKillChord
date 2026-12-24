"""third-party-notices.md とゲーム内のクレジット用 JSON の、素材の名前と権利者がそろっているかを調べる。"""
from pathlib import Path
import json
import sys

REPOSITORY_ROOT = Path(__file__).resolve().parents[3]
MARKDOWN_PATH = Path("third-party-notices.md")
JSON_PATH = Path("KillChordUnity/Assets/StreamingAssets/Credits/third-party-notices.json")

# ゲームに載せない素材の節。照合しない。
EXCLUDED_SECTION = "載せていないもの"
# JSON だけにある、ライブラリ共通の許諾文。素材ではないので照合しない。
SHARED_LICENSE_NAMES = {"MIT License"}
PROVIDER_PREFIX = "- **提供元**:"


def normalize_name(name: str) -> str:
    """補足の括弧（全角）より前を、比べる名前にする。"""
    return name.split("（", 1)[0].strip()


def read_markdown(text: str) -> list[tuple[str, str]]:
    """文書から（名前, 権利者）を取り出す。提供元の行がある節と、表の行を素材として読む。"""
    notices = []
    section = ""
    is_code = False
    is_table_body = False
    for line in text.splitlines():
        if line.startswith("```"):
            is_code = not is_code
            continue
        if is_code:
            continue
        if line.startswith("## "):
            section = line[3:].strip()
            is_table_body = False
            continue
        if section == EXCLUDED_SECTION:
            continue
        if line.startswith(PROVIDER_PREFIX):
            notices.append((normalize_name(section), line[len(PROVIDER_PREFIX):].strip()))
            continue
        if not line.startswith("|"):
            is_table_body = False
            continue
        cells = [cell.strip() for cell in line.strip().strip("|").split("|")]
        if all(cell and set(cell) <= set("-:") for cell in cells):
            is_table_body = True
        elif is_table_body:
            notices.append((normalize_name(cells[0]), cells[1]))
    return notices


def read_json(text: str) -> list[tuple[str, str]]:
    """クレジット用 JSON から（名前, 権利者）を取り出す。"""
    return [
        (normalize_name(notice["name"]), notice["holder"].strip())
        for notice in json.loads(text)["notices"]
        if notice["name"] not in SHARED_LICENSE_NAMES
    ]


def compare(markdown: list[tuple[str, str]], credits: list[tuple[str, str]]) -> list[str]:
    """食い違いの説明を返す。そろっていれば空になる。"""
    errors = []
    for label, notices in ((MARKDOWN_PATH.name, markdown), (JSON_PATH.name, credits)):
        names = [name for name, _ in notices]
        if not names:
            errors.append(f"{label} から素材を1件も読めません")
        errors += [f"{label} に「{name}」が重複しています" for name in sorted(set(names)) if names.count(name) > 1]

    markdown_holders = dict(markdown)
    credit_holders = dict(credits)
    errors += [f"「{name}」が {JSON_PATH.name} にありません" for name in markdown_holders if name not in credit_holders]
    errors += [f"「{name}」が {MARKDOWN_PATH.name} にありません" for name in credit_holders if name not in markdown_holders]
    errors += [
        f"「{name}」の権利者が違います（{MARKDOWN_PATH.name}: {holder} / {JSON_PATH.name}: {credit_holders[name]}）"
        for name, holder in markdown_holders.items()
        if name in credit_holders and holder != credit_holders[name]
    ]
    return errors


def main() -> int:
    markdown = read_markdown((REPOSITORY_ROOT / MARKDOWN_PATH).read_text(encoding="utf-8"))
    credits = read_json((REPOSITORY_ROOT / JSON_PATH).read_text(encoding="utf-8-sig"))
    errors = compare(markdown, credits)
    for error in errors:
        print(f"::error file={MARKDOWN_PATH}::{error}")
    if errors:
        return 1
    print(f"{len(markdown)} 件の素材の名前と権利者がそろっています。")
    return 0


if __name__ == "__main__":
    sys.exit(main())
