"""第1章の動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import re
import sys
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
os.makedirs(OUT, exist_ok=True)
W, H = 1920, 1080
sys.path.insert(0, os.path.join(HERE, "..", "..", "tools"))
from movie_common import find_font

FONT_PATH = find_font()


def f(size):
    return ImageFont.truetype(FONT_PATH, size)


BG = (250, 248, 244)
INK = (40, 40, 48)
MUTE = (130, 130, 142)
MB = (70, 120, 200)
PU = (220, 110, 60)
OK = (46, 145, 85)
NG = (200, 60, 60)
CARD = (255, 255, 255)
CODEBG = (40, 42, 54)
KW = (198, 120, 221)
TY = (97, 175, 239)
CM = (120, 150, 120)
TX = (230, 230, 230)
ST = (152, 195, 121)


def new(title=None):
    im = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(im)
    if title:
        d.rectangle((0, 0, W, 120), fill=CARD)
        d.rectangle((0, 116, W, 122), fill=MB)
        d.text((80, 30), title, font=f(54), fill=INK)
        d.text((W - 500, 46), "第1章 MonoBehaviour を知る", font=f(30), fill=MUTE)
    return im, d


def ctext(d, cx, y, t, font, col=INK):
    d.text((cx - d.textlength(t, font=font) / 2, y), t, font=font, fill=col)


def code(d, x, y, w, lines, size=32, hl=None):
    lh = int(size * 1.45)
    h = lh * len(lines) + 46
    d.rounded_rectangle((x, y, x + w, y + h), 16, fill=CODEBG)
    kws = {"using", "public", "class", "private", "void", "float"}
    for i, line in enumerate(lines):
        yy = y + 23 + i * lh
        if hl and i in hl:
            d.rectangle((x + 6, yy - 5, x + w - 6, yy + lh - 9), fill=(70, 60, 40))
        cx = x + 30
        if line.strip().startswith("//"):
            d.text((cx, yy), line, font=f(size), fill=CM)
            continue
        for tok in re.split(r"(\W)", line):
            col = KW if tok in kws else TY if tok[:1].isupper() else ST if tok.startswith('"') else TX
            d.text((cx, yy), tok, font=f(size), fill=col)
            cx += d.textlength(tok, font=f(size))
    return h


# 1. title.png
im, d = new()
d.rectangle((0, 380, W, 390), fill=MB)
ctext(d, W / 2, 230, "新規メンバー研修", f(60), MUTE)
ctext(d, W / 2, 420, "第1章 MonoBehaviour を知る", f(102), INK)
ctext(d, W / 2, 580, "GameObject・ライフサイクル・SerializeField と Tooltip", f(44), MB)
im.save(os.path.join(OUT, "title.png"))

# 2. gameobject_component.png
im, d = new("1-1. GameObject と Component")
d.rounded_rectangle((80, 170, 860, 790), 20, fill=(235, 242, 252), outline=MB, width=4)
ctext(d, 470, 200, "GameObject（入れ物）", f(42), MB)
comps = [
    ("Transform", "位置・回転・大きさ（必ず付く）"),
    ("MeshRenderer", "見た目を描く"),
    ("Rotator（自作スクリプト）", "MonoBehaviour を継承して足す機能"),
]
for i, (cn, desc) in enumerate(comps):
    cy = 290 + i * 150
    d.rounded_rectangle((125, cy, 815, cy + 120), 14, fill=CARD, outline=MB if i == 2 else (195, 205, 220), width=3)
    d.text((155, cy + 20), cn, font=f(34), fill=MB if i == 2 else INK)
    d.text((155, cy + 68), desc, font=f(26), fill=MUTE)

code(d, 920, 190, 920, [
    "using UnityEngine;",
    "",
    "public class Rotator : MonoBehaviour",
    "{",
    "    private void Update()",
    "    {",
    "        transform.Rotate(0f, 90f * Time.deltaTime, 0f);",
    "    }",
    "}",
], 30, hl={2, 4})
ctext(d, 1380, 670, "Component として付けるには MonoBehaviour を継承", f(30), INK)
im.save(os.path.join(OUT, "gameobject_component.png"))

# 3. lifecycle_table.png
im, d = new("1-2. ライフサイクル（呼ばれる順番）")
rows = [
    ("Awake", "生成された直後に 1 回", "自分の中の準備"),
    ("OnEnable", "有効になるたび", "イベントの購読"),
    ("Start", "最初の Update の直前に 1 回", "他のオブジェクトを使う準備"),
    ("Update", "毎フレーム", "入力・移動"),
    ("OnDisable", "無効になるたび", "イベントの購読解除"),
    ("OnDestroy", "破棄されるとき", "後片付け"),
]
d.rounded_rectangle((80, 150, W - 80, 210), 12, fill=MB)
d.text((120, 164), "メソッド", font=f(30), fill=CARD)
d.text((420, 164), "呼ばれるとき", font=f(30), fill=CARD)
d.text((1080, 164), "よく使う用途", font=f(30), fill=CARD)
for i, (m, w, u) in enumerate(rows):
    y = 216 + i * 74
    d.rounded_rectangle((80, y, W - 80, y + 66), 10, fill=CARD, outline=(220, 222, 230), width=2)
    d.text((120, y + 16), m, font=f(30), fill=MB)
    d.text((420, y + 16), w, font=f(28), fill=INK)
    d.text((1080, y + 16), u, font=f(28), fill=MUTE)

d.rounded_rectangle((80, 680, W - 80, 825), 16, fill=(253, 240, 232), outline=PU, width=4)
d.text((120, 700), "注意: 別々の GameObject の Awake 同士・Start 同士の順番は決まっていない！", font=f(34), fill=PU)
d.text((120, 758), "「A の Start の後に B の Start」に頼ると壊れる → 初期化管理は第7章で扱う", font=f(28), fill=INK)
im.save(os.path.join(OUT, "lifecycle_table.png"))

# 4. serialize_field.png
im, d = new("1-3. インスペクターに出すルール")
code(d, 100, 175, W - 200, [
    '[SerializeField, Tooltip("1秒あたりの回転角度。")]',
    "private float _degreesPerSecond = 90f;",
], 34, hl={0, 1})

rules = [
    ("✓", OK, "[SerializeField] + Tooltip(\"日本語の説明\") を必ずセットで書く（CG-027）"),
    ("×", NG, "public フィールドでインスペクターに出さない（外から書き換えられるため）"),
    ("✓", OK, "private フィールド名は _（アンダースコア）始まりのキャメルケース（CG-030）"),
]
for i, (mark, col, txt) in enumerate(rules):
    y = 395 + i * 130
    d.rounded_rectangle((100, y, W - 100, y + 104), 16, fill=CARD, outline=(220, 222, 230), width=2)
    ctext(d, 165, y + 20, mark, f(52), col)
    d.text((230, y + 32), txt, font=f(34), fill=INK)
im.save(os.path.join(OUT, "serialize_field.png"))

# 5. combo_hud_view.png
im, d = new("1-4. 実物を見る: ComboHudView")
d.text((80, 145), "Assets/Scripts/Runtime/4.View/InGame/Combo/ComboHudView.cs（抜粋）", font=f(28), fill=MUTE)
code(d, 80, 195, 1140, [
    '[AddComponentMenu("KillChord/View/Combo/ComboHudView")]',
    "public class ComboHudView : MonoBehaviour",
    "{",
    '    [SerializeField, Tooltip("コンボ数を表示するテキストです。")]',
    "    private TextMeshProUGUI _comboText;",
    "",
    "    private void OnDestroy()",
    "    {",
    "        _handle.TryCancel();",
    "        _comboDisposable?.Dispose();",
    "    }",
    "}",
], 27, hl={0, 3, 6})

notes = [
    ("AddComponentMenu (CG-073)", "Add Component 一覧で\n役割ごとに並べる印", MB),
    ("Tooltip 付き SerializeField", "インスペクターで\n迷わないように日本語説明", OK),
    ("OnDestroy で後片付け", "購読解除を忘れると\n破棄後に処理が飛びエラー", PU),
]
for i, (head, body, col) in enumerate(notes):
    y = 205 + i * 190
    d.rounded_rectangle((1260, y, W - 80, y + 165), 16, fill=CARD, outline=col, width=3)
    d.text((1290, y + 20), head, font=f(30), fill=col)
    d.text((1290, y + 72), body, font=f(28), fill=INK)
im.save(os.path.join(OUT, "combo_hud_view.png"))

# 6. summary.png
im, d = new("まとめ と 第1章の演習")
d.rounded_rectangle((90, 170, 920, 770), 20, fill=(235, 242, 252), outline=MB, width=4)
ctext(d, 505, 205, "この章のまとめ", f(46), MB)
sums = [
    "GameObject は入れ物、機能は Component",
    "MonoBehaviour は Unity が決めた順で呼ぶ",
    "別オブジェクト間の Awake/Start 順は不定",
    "[SerializeField, Tooltip(...)] と _camelCase",
    "OnDestroy で購読解除・後片付け",
]
for i, s in enumerate(sums):
    d.text((130, 305 + i * 84), "・" + s, font=f(32), fill=INK)

d.rounded_rectangle((980, 170, W - 90, 770), 20, fill=(253, 240, 232), outline=PU, width=4)
ctext(d, 1405, 205, "✍ 演習（15分）", f(46), PU)
ex = [
    "1. Cube に Rotator を付けて Play",
    "2. 回転速度を [SerializeField, Tooltip]",
    "   付きの _degreesPerSecond にする",
    "3. Awake / Start / OnEnable に Debug.Log",
    "   を書いて Console の順番を確かめる",
    "※ この Rotator は第2章でも使う",
]
for i, line in enumerate(ex):
    d.text((1025, 305 + i * 72), line, font=f(31), fill=INK)
im.save(os.path.join(OUT, "summary.png"))

# 7. credit.png
im, d = new()
ctext(d, W / 2, 300, "ご視聴ありがとうございました", f(72), INK)
ctext(d, W / 2, 470, "VOICEVOX:四国めたん / VOICEVOX:ずんだもん", f(44), MUTE)
ctext(d, W / 2, 560, "制作: Symphony Kill Chord 開発チーム", f(36), MUTE)
im.save(os.path.join(OUT, "credit.png"))
print("Generated assets in", OUT)
