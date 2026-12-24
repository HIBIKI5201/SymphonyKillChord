"""check_third_party_notices の読み取りと照合を確かめる。"""
import json
import unittest

import check_third_party_notices as tool

MARKDOWN = """# Notices

## ライブラリA（補足）

- **提供元**: A社

```
## コードの中の見出し
| x | y |
```

## 表

| 名前 | 権利者 |
| --- | --- |
| B（Windows だけ） | B氏 |

## 載せていないもの

| 名前 | 権利者 |
| --- | --- |
| C | C氏 |
"""


def credits(*items):
    return tool.read_json(json.dumps({"notices": [{"name": name, "holder": holder} for name, holder in items]}))


class CheckThirdPartyNoticesTest(unittest.TestCase):
    def test_reads_sections_and_tables(self):
        self.assertEqual(tool.read_markdown(MARKDOWN), [("ライブラリA", "A社"), ("B", "B氏")])

    def test_matching_files_have_no_error(self):
        errors = tool.compare(
            tool.read_markdown(MARKDOWN),
            credits(("ライブラリA", "A社"), ("B", "B氏"), ("MIT License", "")))
        self.assertEqual(errors, [])

    def test_reports_item_only_in_markdown(self):
        errors = tool.compare(tool.read_markdown(MARKDOWN), credits(("ライブラリA", "A社")))
        self.assertEqual(len(errors), 1)
        self.assertIn("「B」", errors[0])

    def test_reports_item_only_in_json(self):
        errors = tool.compare(
            tool.read_markdown(MARKDOWN), credits(("ライブラリA", "A社"), ("B", "B氏"), ("D", "D氏")))
        self.assertEqual(len(errors), 1)
        self.assertIn("「D」", errors[0])

    def test_reports_different_holder(self):
        errors = tool.compare(tool.read_markdown(MARKDOWN), credits(("ライブラリA", "A社"), ("B", "別人")))
        self.assertEqual(len(errors), 1)
        self.assertIn("権利者", errors[0])


if __name__ == "__main__":
    unittest.main()
