"""シーン・Prefab・アセット・コードが指定している Cue が、CRI の Cue シートに実在するかを調べる。

Cue の名前は文字列で指定しているため、Cue シートを書き出し直して名前が変わったり消えたりしても、
コンパイルでは気づけず、実行時に音が鳴らないだけになる。この検査は、その参照切れを一覧にする。

使い方（標準ライブラリだけで動く）:
    python KillChordConductor/Tools/sound/check_cue_names.py            # 参照切れがあれば終了コード 1
    python KillChordConductor/Tools/sound/check_cue_names.py --unused   # 参照が見つからない Cue も表示する
"""
from __future__ import annotations

import argparse
import os
import re
import struct
import sys
from collections.abc import Iterator
from dataclasses import dataclass
from pathlib import Path
from typing import Any

STREAMING_ASSETS = "Assets/StreamingAssets"
ASSET_ROOTS = ("Assets/Level",)
CODE_ROOTS = ("Assets/Scripts",)
# ビルドに入らない開発用のシーンは、試作用の Cue シートを指しているものがあるため調べない。
EXCLUDED_DIRECTORIES = ("Assets/Level/Scenes/Develop",)
ASSET_SUFFIXES = (".asset", ".prefab", ".unity")

# Cue の名前を入れる項目。_cueName、_voiceCueName、_stageClearVoiceCueNameGood、_defaultButtonActivationCue など。
CUE_FIELD = r"(?:\w*[cC]ueName\w*|\w*Cue|_cue)"
SHEET_FIELD = r"_cueSheet(?:Name)?"
SCALAR = re.compile(r"^\s*(?:- )?(?P<field>\w+): *(?P<value>.*?)\s*$")
OVERRIDE_PATH = re.compile(r"^\s*propertyPath: *(?P<path>\S+)\s*$")
OVERRIDE_VALUE = re.compile(r"^\s*value: *(?P<value>.*?)\s*$")
CODE_LITERAL = re.compile(r'"(?P<value>(?:SE|BGM|VOICE)_\w+)"')
NAME = re.compile(r"^\w+$")

UTF_FORMATS = {
    0: ">B", 1: ">b", 2: ">H", 3: ">h", 4: ">I", 5: ">i",
    6: ">Q", 7: ">q", 8: ">f", 9: ">d", 10: ">I", 11: ">II",
}
UTF_STRING = 10
UTF_BINARY = 11


@dataclass(frozen=True)
class Reference:
    """Cue または Cue シートの名前を指定している1か所。"""

    name: str
    path: str
    line: int


def read_utf_table(data: bytes) -> list[dict[str, Any]]:
    """CRI の @UTF テーブルを、行ごとの辞書へ読み込む。"""
    if data[:4] != b"@UTF":
        raise ValueError("@UTF テーブルではありません。")
    _, _, rows, strings, binaries, _, column_count, row_length, row_count = struct.unpack(">IHHIIIHHI", data[4:32])
    base = 8

    def read_string(offset: int) -> str:
        start = base + strings + offset
        return data[start:data.index(b"\0", start)].decode("utf-8")

    def read_value(kind: int, position: int) -> tuple[Any, int]:
        layout = UTF_FORMATS[kind]
        values = struct.unpack_from(layout, data, position)
        end = position + struct.calcsize(layout)
        if kind == UTF_STRING:
            return read_string(values[0]), end
        if kind == UTF_BINARY:
            start = base + binaries + values[0]
            return data[start:start + values[1]], end
        return values[0], end

    columns: list[tuple[str, int, bool, Any]] = []
    position = 32
    for _ in range(column_count):
        flags = data[position]
        position += 1
        name = ""
        if flags & 0x10:
            name = read_string(struct.unpack_from(">I", data, position)[0])
            position += 4
        constant = None
        if flags & 0x20:
            constant, position = read_value(flags & 0x0F, position)
        columns.append((name, flags & 0x0F, bool(flags & 0x40), constant))

    table = []
    for index in range(row_count):
        position = base + rows + index * row_length
        row = {}
        for name, kind, is_per_row, constant in columns:
            row[name] = constant
            if is_per_row:
                row[name], position = read_value(kind, position)
        table.append(row)
    return table


def read_cue_names(acb_path: Path) -> set[str]:
    """Cue シートに入っている Cue の名前を読み込む。"""
    header = read_utf_table(acb_path.read_bytes())[0]
    return {row["CueName"] for row in read_utf_table(header["CueNameTable"])}


def iterate_files(project: Path, roots: tuple[str, ...], suffixes: tuple[str, ...]) -> Iterator[Path]:
    """検査するファイルを、パスの順に返す。"""
    for root in roots:
        for directory, directories, files in os.walk(project / root):
            directories[:] = sorted(
                name for name in directories
                if Path(directory, name).relative_to(project).as_posix() not in EXCLUDED_DIRECTORIES)
            for name in sorted(files):
                if name.endswith(suffixes):
                    yield Path(directory, name)


def unquote(value: str) -> str:
    """YAML の引用符を外す。"""
    return value[1:-1] if len(value) >= 2 and value[0] == value[-1] and value[0] in "'\"" else value


def collect_asset_references(path: Path, label: str) -> tuple[list[Reference], list[Reference]]:
    """アセットが指定している Cue と Cue シートの名前を集める。"""
    cues: list[Reference] = []
    sheets: list[Reference] = []
    override_field = ""
    for number, line in enumerate(path.read_text(encoding="utf-8", errors="replace").splitlines(), 1):
        # Prefab の上書きは propertyPath と value の2行で表される。
        if match := OVERRIDE_PATH.match(line):
            override_field = match["path"].rsplit(".", 1)[-1]
            continue
        if override_field and (match := OVERRIDE_VALUE.match(line)):
            field, value, override_field = override_field, unquote(match["value"]), ""
        elif match := SCALAR.match(line):
            field, value = match["field"], unquote(match["value"])
        else:
            continue
        if not NAME.match(value):
            continue
        if re.fullmatch(SHEET_FIELD, field):
            sheets.append(Reference(value, label, number))
        elif re.fullmatch(CUE_FIELD, field):
            cues.append(Reference(value, label, number))
    return cues, sheets


def collect_code_references(path: Path, label: str) -> list[Reference]:
    """コードに直接書かれている Cue の名前を集める。"""
    return [
        Reference(match["value"], label, number)
        for number, line in enumerate(path.read_text(encoding="utf-8-sig", errors="replace").splitlines(), 1)
        if not line.lstrip().startswith("//")
        for match in CODE_LITERAL.finditer(line)
    ]


def check(project: Path) -> tuple[list[Reference], list[Reference], set[str], int]:
    """参照切れの Cue、参照切れの Cue シート、参照が見つからない Cue、調べた参照の数を返す。"""
    acb_paths = sorted((project / STREAMING_ASSETS).glob("*.acb"))
    if not acb_paths:
        raise FileNotFoundError(f"Cue シート（.acb）が見つかりません: {project / STREAMING_ASSETS}")
    cue_names = set().union(*(read_cue_names(path) for path in acb_paths))
    sheet_names = {path.stem for path in acb_paths}

    cues: list[Reference] = []
    sheets: list[Reference] = []
    for path in iterate_files(project, ASSET_ROOTS, ASSET_SUFFIXES):
        found_cues, found_sheets = collect_asset_references(path, path.relative_to(project).as_posix())
        cues += found_cues
        sheets += found_sheets
    for path in iterate_files(project, CODE_ROOTS, (".cs",)):
        cues += collect_code_references(path, path.relative_to(project).as_posix())

    missing_cues = [reference for reference in cues if reference.name not in cue_names]
    missing_sheets = [reference for reference in sheets if reference.name not in sheet_names]
    return missing_cues, missing_sheets, cue_names - {reference.name for reference in cues}, len(cues) + len(sheets)


def main(arguments: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Cue の参照切れを調べる。")
    parser.add_argument("--project", type=Path, default=Path(__file__).resolve().parents[3] / "KillChordUnity")
    parser.add_argument("--unused", action="store_true", help="参照が見つからない Cue も表示する。")
    options = parser.parse_args(arguments)

    missing_cues, missing_sheets, unused, count = check(options.project)
    prefix = "::error " if os.environ.get("GITHUB_ACTIONS") else ""
    for kind, references in (("Cue", missing_cues), ("Cue シート", missing_sheets)):
        for reference in references:
            location = f"file=KillChordUnity/{reference.path},line={reference.line}::" if prefix else ""
            print(f"{prefix}{location}{kind} がありません: {reference.name} ({reference.path}:{reference.line})")
    if options.unused:
        print(f"参照が見つからない Cue: {len(unused)} 件（コードで名前を組み立てる参照は数えていない）")
        for name in sorted(unused):
            print(f"  {name}")
    print(f"{count} か所の参照を調べ、参照切れは {len(missing_cues) + len(missing_sheets)} 件です。")
    return 1 if missing_cues or missing_sheets else 0


if __name__ == "__main__":
    sys.exit(main())
