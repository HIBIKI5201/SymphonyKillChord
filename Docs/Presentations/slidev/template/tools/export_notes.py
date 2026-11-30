"""slides.md のスピーカーノートを抽出して notes.json へ保存する。"""
import json
import re
import sys

src = sys.argv[1] if len(sys.argv) > 1 else "slides.md"
dst = sys.argv[2] if len(sys.argv) > 2 else "notes.json"
text = open(src, encoding="utf-8").read()
notes = [re.sub(r"\s+", " ", m.group(1).strip()) for m in re.finditer(r"<!--\s*(【\d+:\d+〜\d+:\d+】.*?)\s*-->", text, re.S)]
with open(dst, "w", encoding="utf-8") as fp:
    json.dump(notes, fp, ensure_ascii=False, indent=0)
print(f"wrote {len(notes)} notes to {dst}")
