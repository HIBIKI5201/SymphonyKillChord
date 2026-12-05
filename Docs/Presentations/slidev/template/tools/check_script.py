"""slides.md のスピーカーノートから、各スライドの持ち時間・文字数・読み上げ速度(字/分)を検算する。"""
import re
import sys

path = sys.argv[1] if len(sys.argv) > 1 else "slides.md"
text = open(path, encoding="utf-8").read()
slides = re.split(r"\n---\n", text)

# 先頭frontmatterは1枚目と結合
entries = []
cur_slide = 0
total_sec = 0
total_chars = 0

for block in text.split("\n---\n"):
    m = re.search(r"<!--\s*【(\d+):(\d+)〜(\d+):(\d+)】(.*?)-->", block, re.S)
    if not m:
        continue
    cur_slide += 1
    s1 = int(m.group(1)) * 60 + int(m.group(2))
    s2 = int(m.group(3)) * 60 + int(m.group(4))
    dur = s2 - s1
    body = re.sub(r"\s+", "", m.group(5).strip())
    chars = len(body)
    cpm = chars / dur * 60 if dur > 0 else 0
    total_sec += dur
    total_chars += chars
    # タイトル抽出
    t = re.search(r'heading:\s*"([^"]+)"|head:\s*"([^"]+)"|<h1[^>]*>(.*?)</h1>', block, re.S)
    title = ""
    if t:
        title = next(g for g in t.groups() if g is not None)
        title = re.sub(r"<[^>]+>", " ", title).strip()
    flag = ""
    if dur >= 15 and cpm > 390:
        flag = "  [速め!]"
    elif dur >= 15 and cpm < 240:
        flag = "  [遅め]"
    print(f"P{cur_slide:02d}  {m.group(1)}:{m.group(2)}-{m.group(3)}:{m.group(4)} ({dur:2d}s)  {chars:3d}字  {cpm:5.0f}字/分  {title}{flag}")

print("-" * 78)
print(f"合計: {cur_slide}枚 / {total_sec // 60}:{total_sec % 60:02d} ({total_sec}秒) / {total_chars}字 / 平均 {total_chars / total_sec * 60:.0f}字/分")
