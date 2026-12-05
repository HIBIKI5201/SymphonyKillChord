"""台本のセリフを VOICEVOX エンジンで合成し、output/<プロジェクト>/voices/NNN.wav に書き出す。

使い方:  python Docs/Movies/tools/synthesize.py <プロジェクト名>
前提:    VOICEVOX を起動しておく（エンジンは http://127.0.0.1:50021）。
台本が変わっていないセリフは作り直さない（voices/index.json で読みと話者を照合する）。
"""
import argparse
import json
import os
import urllib.parse
import urllib.request

from movie_common import SPEAKERS, output_dir, parse_script, project_dir

ENGINE = os.environ.get("VOICEVOX_URL", "http://127.0.0.1:50021")


def post(path, body=None):
    data = json.dumps(body).encode("utf-8") if body is not None else b""
    req = urllib.request.Request(ENGINE + path, data=data, method="POST",
                                 headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=120) as res:
        return res.read()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("project")
    args = ap.parse_args()

    try:
        urllib.request.urlopen(ENGINE + "/version", timeout=5).read()
    except OSError:
        raise SystemExit(f"VOICEVOX エンジンにつながらない（{ENGINE}）。VOICEVOX を起動してからやり直す")

    voices = [e for e in parse_script(os.path.join(project_dir(args.project), "script.txt")) if e[0] == "voice"]
    out = os.path.join(output_dir(args.project), "voices")
    os.makedirs(out, exist_ok=True)
    index_path = os.path.join(out, "index.json")
    old = json.load(open(index_path, encoding="utf-8")) if os.path.exists(index_path) else []

    index, made = [], 0
    for i, (_, name, _shown, reading) in enumerate(voices):
        style = SPEAKERS[name]["style"]
        entry = {"file": f"{i:03d}.wav", "speaker": name, "style": style, "reading": reading}
        wav = os.path.join(out, entry["file"])
        if not (i < len(old) and old[i] == entry and os.path.exists(wav)):
            q = urllib.parse.urlencode({"speaker": style, "text": reading})
            query = json.loads(post(f"/audio_query?{q}"))
            with open(wav, "wb") as f:
                f.write(post(f"/synthesis?speaker={style}", query))
            made += 1
        index.append(entry)
    for name in os.listdir(out):  # 台本から消えたセリフの音声を片付ける
        if name.endswith(".wav") and name not in {e["file"] for e in index}:
            os.remove(os.path.join(out, name))
    with open(index_path, "w", encoding="utf-8") as f:
        json.dump(index, f, ensure_ascii=False, indent=2)
    print(f"セリフ {len(index)} 件（新しく合成 {made} 件）→ {out}")


if __name__ == "__main__":
    main()
