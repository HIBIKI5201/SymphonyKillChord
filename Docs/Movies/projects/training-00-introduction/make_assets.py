"""第0章の動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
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
ACC = (65, 115, 200)
PU = (220, 110, 60)
OK = (46, 145, 85)
CARD = (255, 255, 255)
CODEBG = (40, 42, 54)


def new(title=None):
    im = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(im)
    if title:
        d.rectangle((0, 0, W, 120), fill=CARD)
        d.rectangle((0, 116, W, 122), fill=ACC)
        d.text((80, 30), title, font=f(54), fill=INK)
        d.text((W - 360, 46), "第0章 はじめに", font=f(32), fill=MUTE)
    return im, d


def ctext(d, cx, y, t, font, col=INK):
    d.text((cx - d.textlength(t, font=font) / 2, y), t, font=font, fill=col)


# 1. title.png
im, d = new()
d.rectangle((0, 380, W, 390), fill=ACC)
ctext(d, W / 2, 230, "新規メンバー研修", f(60), MUTE)
ctext(d, W / 2, 420, "第0章 はじめに", f(110), INK)
ctext(d, W / 2, 580, "ゲームの概要・リポジトリ構成・研修の進め方", f(46), ACC)
im.save(os.path.join(OUT, "title.png"))

# 2. game_overview.png
im, d = new("0-1. Symphony Kill Chord とは")
d.rounded_rectangle((120, 160, W - 120, 310), 20, fill=(235, 242, 252), outline=ACC, width=4)
ctext(d, W / 2, 195, "「独自のビートで爽快バトル」", f(56), ACC)
ctext(d, W / 2, 260, "TPS の 3D アクション × リズム要素のゲーム", f(34), INK)

cards = [
    ("リズムに合わせて行動", "BGM のリズムに合わせて攻撃や回避を行う"),
    ("スキルが発動する", "リズム判定に成功すると、装備したスキルが発動"),
    ("自分でリズムを選ぶ", "状況を見て「どんなリズムを刻むか」を自分で考える"),
    ("対応環境・エンジン", "メイン: Android ／ サブ: Windows (Steam) ／ Unity 6"),
]
for i, (head, desc) in enumerate(cards):
    y = 350 + i * 118
    d.rounded_rectangle((120, y, W - 120, y + 96), 16, fill=CARD, outline=(215, 215, 224), width=2)
    d.ellipse((150, y + 22, 202, y + 74), fill=ACC)
    ctext(d, 176, y + 28, str(i + 1), f(32), CARD)
    d.text((230, y + 14), head, font=f(36), fill=INK)
    d.text((230, y + 54), desc, font=f(28), fill=MUTE)
im.save(os.path.join(OUT, "game_overview.png"))

# 3. three_repos.png
im, d = new("0-2. 3つのリポジトリと設計ルール")
rows = [
    ("SymphonyKillChord", "ゲーム本体の Unity プロジェクト", "毎日触る", ACC),
    ("SymphonyFramework", "シーン遷移・サービス共有・セーブ等の共通基盤", "調べるとき", OK),
    ("SymphonyKillChord_Specifications", "Notion 仕様書の写し（CI が 3 時間ごと更新）", "検索・AI用", PU),
]
for i, (name, body, when, col) in enumerate(rows):
    y = 160 + i * 130
    d.rounded_rectangle((80, y, W - 80, y + 108), 16, fill=CARD, outline=col, width=3)
    d.text((115, y + 18), name, font=f(34), fill=col)
    d.text((115, y + 60), body, font=f(28), fill=INK)
    d.rounded_rectangle((W - 330, y + 26, W - 110, y + 82), 12, fill=(242, 244, 248))
    ctext(d, W - 220, y + 36, when, f(28), col)

d.rounded_rectangle((80, 565, W - 80, 825), 18, fill=CODEBG)
d.text((115, 588), "Assets/Scripts/ にある設計ルールの 3 ファイル（研修後半で読む練習をする）", font=f(30), fill=(180, 195, 220))
rules = [
    ("DesignPhilosophy.md", "設計思想（レイヤーの分け方）"),
    ("DesignClassRoles.md", "クラスの役割（Presenter / ViewModel など）"),
    ("CodeGuidelines.md", "コード規約（CG-xxx の番号付きルール）"),
]
for i, (fn, desc) in enumerate(rules):
    y = 642 + i * 56
    d.text((130, y), fn, font=f(32), fill=(97, 175, 239))
    d.text((620, y), "… " + desc, font=f(30), fill=(235, 235, 240))
im.save(os.path.join(OUT, "three_repos.png"))

# 4. source_of_truth.png
im, d = new("0-3. 正本はどこか")
boxes = [
    (100, ACC, (235, 242, 252), "ゲームの仕様の正本", "Notion「プロジェクト ドキュメント」",
     ["仕様の決定・変更はまず Notion が正", "Specifications リポジトリは自動コピー"]),
    (990, PU, (253, 240, 232), "設計とコード規約の正本", "リポジトリの 3 ファイル",
     ["DesignPhilosophy.md", "DesignClassRoles.md / CodeGuidelines.md"]),
]
for x, col, bg, head, sub, lines in boxes:
    d.rounded_rectangle((x, 180, x + 830, 570), 20, fill=bg, outline=col, width=4)
    ctext(d, x + 415, 215, head, f(44), col)
    ctext(d, x + 415, 295, sub, f(34), INK)
    for i, line in enumerate(lines):
        ctext(d, x + 415, 385 + i * 56, "・" + line, f(30), MUTE)

d.rounded_rectangle((100, 620, W - 100, 790), 18, fill=CARD, outline=INK, width=3)
ctext(d, W / 2, 655, "この研修は「正本の読み方の案内」", f(42), INK)
ctext(d, W / 2, 718, "研修と正本で食い違ったら、必ず正本を信じる", f(36), PU)
im.save(os.path.join(OUT, "source_of_truth.png"))

# 5. how_to_learn.png
im, d = new("0-4. 研修の進め方")
steps = [
    ("1", "第1章から順番に読む", "各章の目安は 20〜45 分"),
    ("2", "各章末の「演習」を解く", "必ず手を動かして確認する"),
    ("3", "「確認クイズ」で理解チェック", "答えられたら次の章へ進む"),
    ("4", "第12章 総合演習で PR を出す", "小さな機能を全レイヤーに足す"),
]
for i, (n, a, b) in enumerate(steps):
    y = 160 + i * 125
    d.ellipse((110, y + 6, 198, y + 94), fill=ACC)
    ctext(d, 154, y + 26, n, f(44), CARD)
    d.text((235, y + 6), a, font=f(42), fill=INK)
    d.text((237, y + 58), b, font=f(30), fill=MUTE)

d.rounded_rectangle((110, 675, W - 110, 825), 18, fill=(253, 240, 232), outline=PU, width=4)
d.text((150, 695), "15分ルール：一人で悩む時間は 15 分まで！", font=f(38), fill=PU)
d.text((150, 755), "チャンネルで「何をしようとして・何を試して・何が起きたか」を書いて質問しよう", font=f(30), fill=INK)
im.save(os.path.join(OUT, "how_to_learn.png"))

# 6. credit.png
im, d = new()
ctext(d, W / 2, 300, "ご視聴ありがとうございました", f(72), INK)
ctext(d, W / 2, 470, "VOICEVOX:四国めたん / VOICEVOX:ずんだもん", f(44), MUTE)
ctext(d, W / 2, 560, "制作: Symphony Kill Chord 開発チーム", f(36), MUTE)
im.save(os.path.join(OUT, "credit.png"))
print("Generated assets in", OUT)
