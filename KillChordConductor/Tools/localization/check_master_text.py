"""マスターデータの日本語の文に、英訳が登録されているかを調べる。

マスターデータの文は、日本語の文そのもののハッシュをキーにして MasterText テーブルから訳を引く。
そのため、日本語を1文字でも書き換えると英訳との結び付きが切れ、英語表示でも日本語が出る。
この検査は、画面に出る文のうち英訳が見つからないものを一覧にする。

使い方（PyYAML が要る。無ければ `pip install pyyaml`）:
    python KillChordConductor/Tools/localization/check_master_text.py            # 警告を出す（終了コード 0）
    python KillChordConductor/Tools/localization/check_master_text.py --strict   # 抜けがあれば終了コード 1
"""
from __future__ import annotations

import argparse
import hashlib
import os
import re
import sys
from collections.abc import Iterator
from dataclasses import dataclass, field
from pathlib import Path

import yaml

DATA_ROOT = "Assets/Level/Data"
SHARED_TABLE = "Assets/Localization/Tables/MasterText Shared Data.asset"
ENGLISH_TABLE = "Assets/Localization/Tables/MasterText_en.asset"

# 画面に出る文を持つ項目。_plannerMemo や _inspectorSummary のような編集用の項目は入れない。
DISPLAY_FIELDS = {
    "SkillDetail",
    "_attackName",
    "_body",
    "_conditionText",
    "_defeatTips",
    "_displayName",
    "_displayText",
    "_flavorText",
    "_guideMessageText",
    "_mainMissionText",
    "_skillDetail",
    "_stageName",
    "_text",
    "_tips",
    "_title",
}

JAPANESE = re.compile(r"[ぁ-んァ-ヶ一-龠]")
DOCUMENT_HEADER = re.compile(r"^(--- !u!\d+ &-?\d+).*$", re.M)


class UnityLoader(yaml.SafeLoader):
    """Unity のアセットに付く独自タグを読み飛ばすローダー。"""


UnityLoader.add_multi_constructor(
    "tag:unity3d.com,2011:", lambda loader, suffix, node: loader.construct_mapping(node, deep=True)
)


@dataclass
class MissingText:
    """英訳が見つからない文と、その文を持つ場所。"""

    source: str
    places: list[tuple[str, str]] = field(default_factory=list)


def load_documents(path: Path) -> list[dict]:
    """Unity のアセットを読み、中のオブジェクトを並べて返す。"""
    # 「stripped」が付いた見出しは YAML として読めないため、見出しの後ろを落とす。
    text = DOCUMENT_HEADER.sub(r"\1", path.read_text(encoding="utf-8-sig"))
    return [document for document in yaml.load_all(text, UnityLoader) if document]


def create_key(source: str) -> str:
    """日本語の文から訳文テーブルのキーを作る。MasterTextKey.Create と同じ計算にそろえる。"""
    normalized = source.replace("\r\n", "\n").replace("\r", "\n").strip()
    return "mt." + hashlib.sha256(normalized.encode("utf-8")).hexdigest()[:16] if normalized else ""


def load_translated_keys(root: Path) -> set[str]:
    """空でない英訳が登録されているキーを集める。"""
    shared = load_documents(root / SHARED_TABLE)[0]["MonoBehaviour"]
    english = load_documents(root / ENGLISH_TABLE)[0]["MonoBehaviour"]
    translated_ids = {row["m_Id"] for row in english["m_TableData"] or [] if row["m_Localized"]}
    return {entry["m_Key"] for entry in shared["m_Entries"] or [] if entry["m_Id"] in translated_ids}


def display_texts(node: object, name: str = "") -> Iterator[tuple[str, str]]:
    """画面に出る項目から、日本語を含む文を項目名と一緒に取り出す。"""
    if isinstance(node, dict):
        for key, value in node.items():
            yield from display_texts(value, key)
    elif isinstance(node, list):
        for value in node:
            yield from display_texts(value, name)
    elif isinstance(node, str) and name in DISPLAY_FIELDS and JAPANESE.search(node):
        yield name, node


def check(root: Path) -> list[MissingText]:
    """マスターデータを調べ、英訳が見つからない文を返す。同じ文は1件にまとめる。"""
    translated = load_translated_keys(root)
    missing: dict[str, MissingText] = {}
    for path in sorted((root / DATA_ROOT).rglob("*.asset")):
        for document in load_documents(path):
            for name, source in display_texts(document):
                key = create_key(source)
                if key not in translated:
                    place = (path.relative_to(root).as_posix(), name)
                    missing.setdefault(key, MissingText(source)).places.append(place)
    return list(missing.values())


def main(argv: list[str] | None = None) -> int:
    """エントリポイント。"""
    # Windows のコンソールの文字コードで、日本語の出力が止まらないようにする。
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--root", default="KillChordUnity", help="Unity プロジェクトのフォルダ")
    parser.add_argument("--strict", action="store_true", help="抜けがあれば終了コード 1 にする")
    args = parser.parse_args(argv)

    missing = check(Path(args.root))
    annotate = os.environ.get("GITHUB_ACTIONS") == "true"
    for item in missing:
        summary = " ".join(item.source.split())[:60]
        for path, name in item.places:
            if annotate:
                print(f"::warning file={args.root}/{path},title=英訳の抜け::{name}: {summary}")
            else:
                print(f"{path}: {name}: {summary}")
    print(f"英訳が見つからない文は {len(missing)} 件。")
    return 1 if args.strict and missing else 0


if __name__ == "__main__":
    sys.exit(main())
