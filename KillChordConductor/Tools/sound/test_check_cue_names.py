"""check_cue_names.py のテスト。"""
import struct
import tempfile
import unittest
from pathlib import Path

import check_cue_names as checker

STRING = checker.UTF_STRING
BINARY = checker.UTF_BINARY


def build_utf_table(columns: list[tuple[str, int]], rows: list[tuple]) -> bytes:
    """値をすべて行ごとに持つ、最小の @UTF テーブルを作る。"""
    strings = bytearray(b"table\0")
    binaries = bytearray()

    def add_string(value: str) -> int:
        offset = len(strings)
        strings.extend(value.encode() + b"\0")
        return offset

    header = b"".join(struct.pack(">BI", 0x50 | kind, add_string(name)) for name, kind in columns)
    body = bytearray()
    for row in rows:
        for (_, kind), value in zip(columns, row):
            if kind == STRING:
                body += struct.pack(">I", add_string(value))
            else:
                body += struct.pack(">II", len(binaries), len(value))
                binaries.extend(value)
    row_offset = 24 + len(header)
    string_offset = row_offset + len(body)
    binary_offset = string_offset + len(strings)
    row_length = len(body) // len(rows)
    prologue = struct.pack(
        ">IHHIIIHHI", binary_offset + len(binaries), 1, row_offset, string_offset, binary_offset, 0,
        len(columns), row_length, len(rows))
    return b"@UTF" + prologue + header + bytes(body) + bytes(strings) + bytes(binaries)


class CheckCueNamesTest(unittest.TestCase):
    def setUp(self) -> None:
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.project = Path(directory.name)
        names = build_utf_table([("CueName", STRING)], [("SE_Click",), ("BGM_Home",), ("VOICE_Unused",)])
        self.write("Assets/StreamingAssets/Main.acb", build_utf_table([("CueNameTable", BINARY)], [(names,)]))

    def write(self, path: str, content: bytes | str) -> None:
        target = self.project / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(content if isinstance(content, bytes) else content.encode())

    def names(self, references: list[checker.Reference]) -> list[str]:
        return [reference.name for reference in references]

    def test_reads_cue_names_from_acb(self) -> None:
        names = checker.read_cue_names(self.project / "Assets/StreamingAssets/Main.acb")
        self.assertEqual({"SE_Click", "BGM_Home", "VOICE_Unused"}, names)

    def test_reports_missing_cue_and_sheet(self) -> None:
        self.write("Assets/Level/A.asset", "  _cueName: SE_Click\n  - _voiceCueName: VOICE_Gone\n  _cueSheet: Old\n  _cueName: \n")
        cues, sheets, _, count = checker.check(self.project)
        self.assertEqual(["VOICE_Gone"], self.names(cues))
        self.assertEqual(2, cues[0].line)
        self.assertEqual(["Old"], self.names(sheets))
        self.assertEqual(3, count)

    def test_reads_prefab_override(self) -> None:
        self.write("Assets/Level/A.prefab", "      propertyPath: _setting._cueName\n      value: SE_Gone\n      propertyPath: m_Name\n      value: SE_Collider\n")
        cues, _, _, _ = checker.check(self.project)
        self.assertEqual(["SE_Gone"], self.names(cues))

    def test_reads_code_literal_but_not_comment(self) -> None:
        self.write("Assets/Scripts/A.cs", '// "SE_Comment"\nstring a = "SE_Gone"; string b = "BGM_Home";\n')
        cues, _, unused, _ = checker.check(self.project)
        self.assertEqual(["SE_Gone"], self.names(cues))
        self.assertEqual({"SE_Click", "VOICE_Unused"}, unused)

    def test_skips_develop_scenes(self) -> None:
        self.write("Assets/Level/Scenes/Develop/Test/A.unity", "  _cueName: Prototype\n")
        self.assertEqual([], checker.check(self.project)[0])

    def test_exit_code_tells_result(self) -> None:
        self.assertEqual(0, checker.main(["--project", str(self.project)]))
        self.write("Assets/Level/A.asset", "  _cueName: SE_Gone\n")
        self.assertEqual(1, checker.main(["--project", str(self.project)]))

    def test_missing_acb_is_an_error(self) -> None:
        (self.project / "Assets/StreamingAssets/Main.acb").unlink()
        with self.assertRaises(FileNotFoundError):
            checker.check(self.project)


if __name__ == "__main__":
    unittest.main()
