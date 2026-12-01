"""第3章の動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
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
ACC = (55, 145, 120)
MB = (70, 120, 200)
PU = (220, 110, 60)
NG = (200, 60, 60)
CARD = (255, 255, 255)
CODEBG = (40, 42, 54)
KW = (198, 120, 221)
TY = (97, 175, 239)
CM = (120, 150, 120)
TX = (230, 230, 230)


def new(title=None):
    im = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(im)
    if title:
        d.rectangle((0, 0, W, 120), fill=CARD)
        d.rectangle((0, 116, W, 122), fill=ACC)
        d.text((80, 30), title, font=f(54), fill=INK)
        d.text((W - 460, 46), "第3章 なぜ設計を分けるのか", font=f(30), fill=MUTE)
    return im, d


def ctext(d, cx, y, t, font, col=INK):
    d.text((cx - d.textlength(t, font=font) / 2, y), t, font=font, fill=col)


def code(d, x, y, w, lines, size=30, hl=None):
    lh = int(size * 1.45)
    h = lh * len(lines) + 46
    d.rounded_rectangle((x, y, x + w, y + h), 16, fill=CODEBG)
    kws = {"public", "class", "private", "void", "if", "else", "int"}
    for i, line in enumerate(lines):
        yy = y + 23 + i * lh
        if hl and i in hl:
            d.rectangle((x + 6, yy - 5, x + w - 6, yy + lh - 9), fill=(80, 45, 45))
        cx = x + 28
        main_part, sep, comment_part = line.partition("//")
        for tok in re.split(r"(\W)", main_part):
            col = KW if tok in kws else TY if tok[:1].isupper() else TX
            d.text((cx, yy), tok, font=f(size), fill=col)
            cx += d.textlength(tok, font=f(size))
        if sep:
            d.text((cx, yy), "//" + comment_part, font=f(size), fill=CM)
    return h


# 1. title.png
im, d = new()
d.rectangle((0, 380, W, 390), fill=ACC)
ctext(d, W / 2, 230, "新規メンバー研修", f(60), MUTE)
ctext(d, W / 2, 420, "第3章 なぜ設計を分けるのか", f(98), INK)
ctext(d, W / 2, 580, "3つの基底概念と、全部1つに書くと困る理由", f(46), ACC)
im.save(os.path.join(OUT, "title.png"))

# 2. three_concepts.png
im, d = new("3-1. DesignPhilosophy.md の3つの基底概念")
concepts = [
    ("1", "大規模に拡張性のあるシステムであること", "機能やキャラ・スキルが増えても破綻しない構造"),
    ("2", "仕様の変更に柔軟であること", "見た目や入力・ルールの変更が他に波及しない"),
    ("3", "大人数での開発に対応できること", "複数人が別のファイルを触って並行作業できる"),
]
for i, (n, head, desc) in enumerate(concepts):
    y = 175 + i * 175
    d.rounded_rectangle((110, y, W - 110, y + 145), 18, fill=CARD, outline=ACC, width=4)
    d.ellipse((150, y + 28, 238, y + 116), fill=ACC)
    ctext(d, 194, y + 48, n, f(46), CARD)
    d.text((280, y + 28), head, font=f(42), fill=INK)
    d.text((280, y + 84), desc, font=f(30), fill=MUTE)
ctext(d, W / 2, 745, "このあと出てくるレイヤーや役割は、すべてこの 3 つを守るための道具", f(36), ACC)
im.save(os.path.join(OUT, "three_concepts.png"))

# 3. all_in_mono.png
im, d = new("3-2. 全部 MonoBehaviour に書くと…")
code(d, 80, 165, 1180, [
    "public class ComboManager : MonoBehaviour",
    "{",
    "    [SerializeField] private TextMeshProUGUI _text;",
    "    private int _combo;",
    "",
    "    private void Update()",
    "    {",
    "        if (Input.GetKeyDown(KeyCode.J))     // ① 入力",
    "        {",
    "            if (IsOnBeat()) { _combo++; }     // ② ルール",
    "            else { _combo = 0; }",
    "            _text.text = _combo.ToString();   // ③ 表示",
    "            SaveMaxCombo(_combo);             // ④ 保存",
    "        }",
    "    }",
    "}",
], 28, hl={7, 9, 11, 12})

tags = [
    ("① 入力", "キーボード判定が直書き", NG),
    ("② ルール", "ビート判定とコンボ計算", PU),
    ("③ 表示", "TextMeshPro の書き換え", MB),
    ("④ 保存", "最大コンボのセーブ", ACC),
]
for i, (t, desc, col) in enumerate(tags):
    y = 185 + i * 145
    d.rounded_rectangle((1300, y, W - 80, y + 115), 14, fill=CARD, outline=col, width=3)
    d.text((1330, y + 18), t, font=f(34), fill=col)
    d.text((1330, y + 66), desc, font=f(28), fill=INK)
ctext(d, W / 2, 770, "最初は短くて楽だが、仕様が変わるたびにこの 1 ファイルが壊れる", f(34), NG)
im.save(os.path.join(OUT, "all_in_mono.png"))

# 4. problems_table.png
im, d = new("3-2. 仕様変更で何が困るのか")
rows = [
    ("攻撃ボタンをゲームパッドにも対応したい", "入力の書き換えで、ルールも表示も同じファイルを触る"),
    ("コンボの数字に演出を付けたい", "表示担当がルールのコードを読まないと直せない"),
    ("回避でもコンボが続くことにしたい", "回避のクラスがこの MonoBehaviour を直接探すことになる"),
    ("コンボのルールをテストしたい", "シーンを開いて Play し、手でボタンを押すしかない"),
    ("2人で同時に直したい", "同じファイルを触って Git コンフリクトする"),
]
d.rounded_rectangle((80, 155, W - 80, 215), 12, fill=NG)
d.text((115, 170), "仕様変更", font=f(30), fill=CARD)
d.text((760, 170), "困ること", font=f(30), fill=CARD)
for i, (chg, prob) in enumerate(rows):
    y = 228 + i * 112
    d.rounded_rectangle((80, y, W - 80, y + 96), 12, fill=CARD, outline=(225, 200, 200), width=2)
    d.text((115, y + 30), chg, font=f(30), fill=INK)
    d.text((760, y + 30), prob, font=f(29), fill=NG)
im.save(os.path.join(OUT, "problems_table.png"))

# 5. separated.png
im, d = new("3-3. 役割ごとに分けると")
parts = [
    ("ルール", "ComboCount / MissionProgress", "ピュアクラス\nPlay なしでテストできる", PU),
    ("伝達", "ComboHudPresenter", "ルールの結果を画面用に変換\n表示とルールを切り離す", ACC),
    ("表示", "ComboHudView", "MonoBehaviour\n数字を出して揺らす演出だけ", MB),
    ("組み立て", "InGameMissionInitializer", "作ってつなぐ係\nどこでどう組み合わせるか担当", (120, 100, 180)),
]
for i, (role, cls, desc, col) in enumerate(parts):
    x = 80 + (i % 2) * 900
    y = 165 + (i // 2) * 265
    d.rounded_rectangle((x, y, x + 860, y + 235), 18, fill=CARD, outline=col, width=4)
    d.rounded_rectangle((x + 25, y + 22, x + 195, y + 76), 12, fill=col)
    ctext(d, x + 110, y + 32, role, f(32), CARD)
    d.text((x + 220, y + 30), cls, font=f(32), fill=col)
    d.text((x + 35, y + 110), desc, font=f(30), fill=INK)
ctext(d, W / 2, 745, "パッド対応は入力だけ、演出は View だけ触れば済む！", f(40), ACC)
im.save(os.path.join(OUT, "separated.png"))

# 6. design_principles.png
im, d = new("3-4. 設計の指向 と 分けすぎの判断")
items = [
    ("クリーンアーキテクチャ", "層の分け方の土台（第5章）"),
    ("ドメイン駆動設計 (DDD)", "ゲームのルールを中心（ドメイン）に置く"),
    ("SOLID・GRASP", "クラスの責任の分け方の原則"),
    ("KISS", "単純に保つ（役割のないクラスは増やさない）"),
    ("クエリ・コマンド原則", "「値を読むだけ」と「状態を変える」を分ける"),
    ("MVVM", "表示を ViewModel 経由で行う形（第6章）"),
]
for i, (name, desc) in enumerate(items):
    x = 80 + (i % 2) * 900
    y = 160 + (i // 2) * 145
    d.rounded_rectangle((x, y, x + 860, y + 120), 14, fill=CARD, outline=(215, 220, 228), width=2)
    d.text((x + 28, y + 18), name, font=f(33), fill=ACC)
    d.text((x + 28, y + 66), desc, font=f(27), fill=INK)

d.rounded_rectangle((80, 620, W - 80, 815), 16, fill=(253, 240, 232), outline=PU, width=3)
d.text((120, 642), "分けすぎでは？と思ったら", font=f(34), fill=PU)
d.text((120, 696), "何年も大人数で作り変えるための分割。ただし KISS も大切なので迷ったら先輩に聞く。", font=f(28), fill=INK)
d.text((120, 750), "✍ 演習: 好きなゲーム機能（HPバー等）で「仕様変更3つ＋1ファイルの困りごと」を書こう", font=f(28), fill=MUTE)
im.save(os.path.join(OUT, "design_principles.png"))

# 7. credit.png
im, d = new()
ctext(d, W / 2, 300, "ご視聴ありがとうございました", f(72), INK)
ctext(d, W / 2, 470, "VOICEVOX:四国めたん / VOICEVOX:ずんだもん", f(44), MUTE)
ctext(d, W / 2, 560, "制作: Symphony Kill Chord 開発チーム", f(36), MUTE)
im.save(os.path.join(OUT, "credit.png"))
print("Generated assets in", OUT)
