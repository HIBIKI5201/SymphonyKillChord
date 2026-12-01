"""台本から YMM4（v4.57）のプロジェクト .ymmp を作る。YMM4 で手直ししたいとき用（MP4 だけなら不要）。

使い方:  python Docs/Movies/tools/make_ymmp.py <プロジェクト名>
出力:    output/<名前>/<名前>.ymmp（画像は絶対パスで入るので、各自の PC で作る。コミットしない）
ベース:  template/base_v457.ymmp（キャラ設定・アイテムの雛形をそこから複製する）
セリフの長さは、synthesize.py の音声があればその長さ、無ければ文字数からの見積もり。
音声そのものは、YMM4 で開いたときに YMM4 が VOICEVOX で作る。
"""
import argparse
import copy
import json
import os
import re
import uuid
import wave

from movie_common import TEMPLATE, output_dir, parse_script, project_dir

FPS = 60
VOICE_LAYER = {"ずんだもん": 6, "四国めたん": 7}
IMAGE_LAYER = 1
KANJI = re.compile(r"[一-鿿々]")
ASCII_WORD = re.compile(r"[A-Za-z0-9]+")


def anim(v):
    """YMM4 のアニメーション値（固定値）。"""
    point = lambda x: {"Point": {"X": x, "Y": x}, "ControlPoint1": {"X": -0.3, "Y": -0.3},
                       "ControlPoint2": {"X": 0.3, "Y": 0.3}}
    return {"Values": [{"Value": float(v)}], "Span": 0.0, "AnimationType": "なし",
            "Bezier": {"Points": [point(0.0), point(1.0)], "IsQuadratic": False}}


def estimate_seconds(reading):
    """読みから VOICEVOX（話速100）の発話秒数を見積もる。"""
    pauses = len(re.findall(r"[、,]", reading)) * 0.25 + len(re.findall(r"[。！？!?…]", reading)) * 0.45
    text = re.sub(r"[、,。！？!?…「」『』（）()・\s]", "", reading)
    mora = len(KANJI.findall(text)) * 2
    text = KANJI.sub("", text)
    mora += sum(len(w) * 1.5 for w in ASCII_WORD.findall(text))
    text = ASCII_WORD.sub("", text)
    mora += len(re.sub(r"[ゃゅょャュョぁぃぅぇぉァィゥェォ]", "", text))
    return (mora / 7.5 + pauses + 0.2) * 1.1


def voice_seconds(out_dir):
    index_path = os.path.join(out_dir, "voices", "index.json")
    if not os.path.exists(index_path):
        return None
    result = []
    for e in json.load(open(index_path, encoding="utf-8")):
        with wave.open(os.path.join(out_dir, "voices", e["file"])) as w:
            result.append((e["reading"], w.getnframes() / w.getframerate()))
    return result


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("project")
    args = ap.parse_args()
    src, out_dir = project_dir(args.project), output_dir(args.project)

    with open(TEMPLATE, encoding="utf-8-sig") as f:
        doc = json.load(f)
    tl = doc["Timelines"][0]
    proto = {}
    for it in tl["Items"]:
        kind = it["$type"].split(",")[0].rsplit(".", 1)[-1]
        proto[it["CharacterName"] if kind == "VoiceItem" else kind] = it
    chars = {c["Name"]: c for c in doc["Characters"]}
    measured = voice_seconds(out_dir)

    items, images, frame, vi = [], [], 0, 0
    for ev in parse_script(os.path.join(src, "script.txt")):
        if ev[0] == "image":
            images.append((frame, os.path.join(src, "assets", ev[1])))
        elif ev[0] == "pause":
            frame += round(ev[1] * FPS)
        else:
            _, name, shown, reading = ev
            v = copy.deepcopy(proto.get(name) or proto["ずんだもん"])
            if measured and vi < len(measured) and measured[vi][0] == reading:
                sec = measured[vi][1]
            else:
                sec = estimate_seconds(reading)
            length = round((sec + v.get("AdditionalTime", 0.3)) * FPS)
            v.update({"CharacterName": name, "Serif": shown, "Hatsuon": reading,
                      "Pronounce": None, "LipSyncFrames": None, "VoiceCache": None, "VoiceLength": "00:00:00",
                      "VoiceParameter": copy.deepcopy(chars[name]["VoiceParameter"]),
                      "StyleColor": chars[name]["StyleColor"],
                      "Frame": frame, "Length": length, "Layer": VOICE_LAYER.get(name, 7), "Remark": ""})
            items.append(v)
            frame += length
            vi += 1

    total = frame + FPS
    from PIL import Image
    for i, (start, path) in enumerate(images):
        end = images[i + 1][0] if i + 1 < len(images) else total
        img = copy.deepcopy(proto["ImageItem"])
        img.update({"FilePath": path, "Frame": start, "Length": max(end - start, 1), "Layer": IMAGE_LAYER,
                    "Zoom": anim(100.0 * 1920 / Image.open(path).size[0]), "Remark": os.path.basename(path)})
        items.append(img)

    items.sort(key=lambda it: (it["Frame"], it["Layer"]))
    out = os.path.join(out_dir, f"{args.project}.ymmp")
    tl.update({"Items": items, "Length": total, "MaxLayer": max(it["Layer"] for it in items),
               "CurrentFrame": 0, "ID": str(uuid.uuid4())})
    doc["FilePath"] = out
    with open(out, "w", encoding="utf-8") as f:
        json.dump(doc, f, ensure_ascii=False, indent=2)
    print(f"{out}（セリフ {vi} 件、画像 {len(images)} 枚、約 {total / FPS:.0f} 秒、"
          f"長さ: {'音声から' if measured else '見積もり'}）")


if __name__ == "__main__":
    main()
