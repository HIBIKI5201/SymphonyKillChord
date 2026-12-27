"""check_master_text の判定を確かめる。"""
from pathlib import Path
import tempfile
import unittest

import check_master_text as tool

HEADER = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n"


def write(root: Path, relative: str, body: str) -> None:
    path = root / relative
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(HEADER + body, encoding="utf-8")


class CheckMasterTextTest(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)
        write(
            self.root,
            tool.SHARED_TABLE,
            f"  m_Entries:\n  - m_Id: 1\n    m_Key: {tool.create_key('訳がある文')}\n"
            f"  - m_Id: 2\n    m_Key: {tool.create_key('訳が空の文')}\n",
        )
        write(
            self.root,
            tool.ENGLISH_TABLE,
            "  m_TableData:\n  - m_Id: 1\n    m_Localized: Translated\n  - m_Id: 2\n    m_Localized: \n",
        )

    def tearDown(self):
        self.tmp.cleanup()

    def missing_sources(self) -> list[str]:
        return [item.source for item in tool.check(self.root)]

    def test_key_matches_unity_table(self):
        # 値は MasterText Shared Data.asset に登録済みのキー。
        self.assertEqual(tool.create_key("敵兵"), "mt.eede544e5a490cfc")

    def test_key_ignores_line_endings_and_outer_spaces(self):
        self.assertEqual(tool.create_key(" 一行目\r\n二行目\n"), tool.create_key("一行目\n二行目"))

    def test_translated_text_is_not_reported(self):
        write(self.root, f"{tool.DATA_ROOT}/A.asset", "  _stageName: 訳がある文\n")
        self.assertEqual(self.missing_sources(), [])

    def test_changed_or_empty_translation_is_reported(self):
        write(self.root, f"{tool.DATA_ROOT}/A.asset", "  _stageName: 訳がある文。\n  _tips: 訳が空の文\n")
        self.assertEqual(self.missing_sources(), ["訳がある文。", "訳が空の文"])

    def test_nested_and_repeated_text_is_grouped(self):
        write(self.root, f"{tool.DATA_ROOT}/A.asset", "  _items:\n  - _title: 新しい文\n")
        write(self.root, f"{tool.DATA_ROOT}/B.asset", "  _title: 新しい文\n")
        missing = tool.check(self.root)
        self.assertEqual(len(missing), 1)
        self.assertEqual([place[0].split("/")[-1] for place in missing[0].places], ["A.asset", "B.asset"])

    def test_editor_only_and_non_japanese_fields_are_ignored(self):
        write(self.root, f"{tool.DATA_ROOT}/A.asset", "  _plannerMemo: 企画のメモ\n  _title: Stage 01\n")
        self.assertEqual(self.missing_sources(), [])


if __name__ == "__main__":
    unittest.main()
