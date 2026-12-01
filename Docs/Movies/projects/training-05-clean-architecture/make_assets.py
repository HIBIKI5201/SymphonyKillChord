"""第5章の動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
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
ACC = (35, 130, 175)
MB = (70, 120, 200)
PU = (220, 110, 60)
OK = (46, 145, 85)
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
        d.text((80, 30), title, font=f(50), fill=INK)
        d.text((W - 600, 46), "第5章 クリーンアーキテクチャと6レイヤー", font=f(28), fill=MUTE)
    return im, d


def ctext(d, cx, y, t, font, col=INK):
    d.text((cx - d.textlength(t, font=font) / 2, y), t, font=f(font) if isinstance(font, int) else font, fill=col)


def code(d, x, y, w, lines, size=27, hl=None):
    lh = int(size * 1.45)
    h = lh * len(lines) + 42
    d.rounded_rectangle((x, y, x + w, y + h), 16, fill=CODEBG)
    kws = {"public", "interface", "sealed", "class", "bool", "out", "string"}
    for i, line in enumerate(lines):
        yy = y + 21 + i * lh
        if hl and i in hl:
            d.rectangle((x + 6, yy - 4, x + w - 6, yy + lh - 8), fill=(70, 60, 40))
        cx = x + 28
        if line.strip().startswith("//"):
            d.text((cx, yy), line, font=f(size), fill=CM)
            continue
        for tok in re.split(r"(\W)", line):
            col = KW if tok in kws else TY if tok[:1].isupper() else TX
            d.text((cx, yy), tok, font=f(size), fill=col)
            cx += d.textlength(tok, font=f(size))
    return h


# 1. title.png
im, d = new()
d.rectangle((0, 380, W, 390), fill=ACC)
ctext(d, W / 2, 230, "新規メンバー研修", f(60), MUTE)
ctext(d, W / 2, 420, "第5章 クリーンアーキテクチャと6レイヤー", f(82), INK)
ctext(d, W / 2, 580, "フォルダ構成・参照の向き・逆向き呼び出し・クラス役割", f(42), ACC)
im.save(os.path.join(OUT, "title.png"))

# 2. six_layers.png
im, d = new("5-1. フォルダと6つのレイヤー")
layers = [
    ("1.Domain", "データ層", "ピュア", "ゲームのデータとルール", PU),
    ("2.Application", "処理層", "ピュア", "Domain を操作して処理を進める", PU),
    ("3.Adaptor", "伝達層", "ピュア", "Application と View の橋渡し", PU),
    ("4.View", "表示層", "Unity", "画面に出す・入力を受ける", MB),
    ("5.InfraStructure", "データ転送層", "Unity", "ScriptableObject 等からデータを読む", MB),
    ("6.Composition", "初期化層", "両方", "全部を作ってつなぐ", (120, 100, 180)),
]
d.rounded_rectangle((80, 145, W - 80, 198), 10, fill=ACC)
d.text((110, 157), "フォルダ", font=f(27), fill=CARD)
d.text((430, 157), "レイヤー", font=f(27), fill=CARD)
d.text((810, 157), "種類", font=f(27), fill=CARD)
d.text((1000, 157), "役割", font=f(27), fill=CARD)
for i, (fld, lay, kind, role, col) in enumerate(layers):
    y = 206 + i * 68
    d.rounded_rectangle((80, y, W - 80, y + 60), 10, fill=CARD, outline=(218, 222, 230), width=2)
    d.text((110, y + 14), fld, font=f(28), fill=col)
    d.text((430, y + 14), lay, font=f(28), fill=INK)
    d.text((810, y + 14), kind, font=f(28), fill=col)
    d.text((1000, y + 14), role, font=f(28), fill=INK)

d.rounded_rectangle((80, 635, W - 80, 825), 16, fill=CODEBG)
d.text((115, 658), "0.Utility … どの層からも使う小さな道具 ／ 中身は InGame・OutGame・Persistent → 機能フォルダ", font=f(27), fill=(210, 220, 235))
d.text((115, 712), "名前空間はフォルダ構成をそのまま写す（CG-040）:", font=f(27), fill=(180, 195, 220))
d.text((135, 760), "Assets/Scripts/Runtime/1.Domain/InGame/Skill/SkillDefinition.cs  →  namespace KillChord.Runtime.Domain.InGame.Skill", font=f(25), fill=TY)
im.save(os.path.join(OUT, "six_layers.png"))

# 3. dependency_rules.png
im, d = new("5-2. 参照の向き と asmdef による強制")
deps = [
    ("Domain", "なし（何にも依存しない！）", PU),
    ("Application", "Domain", PU),
    ("Adaptor", "Domain・Application", PU),
    ("View", "Adaptor", MB),
    ("InfraStructure", "Domain・Application・View", MB),
    ("Composition", "すべて", (120, 100, 180)),
]
d.rounded_rectangle((90, 155, 1140, 210), 10, fill=ACC)
d.text((125, 167), "レイヤー", font=f(28), fill=CARD)
d.text((450, 167), "参照してよいレイヤー", font=f(28), fill=CARD)
for i, (lay, ref, col) in enumerate(deps):
    y = 220 + i * 74
    d.rounded_rectangle((90, y, 1140, y + 66), 10, fill=CARD, outline=col if i == 0 else (218, 222, 230), width=3 if i == 0 else 2)
    d.text((125, y + 16), lay, font=f(30), fill=col)
    d.text((450, y + 16), ref, font=f(29), fill=PU if i == 0 else INK)

d.rounded_rectangle((1180, 160, W - 90, 440), 18, fill=(253, 240, 232), outline=PU, width=4)
d.text((1215, 192), "Domain は無依存", font=f(38), fill=PU)
d.text((1215, 255), "画面や保存の方法が変わっても\nゲームのルールは影響を受けない！", font=f(30), fill=INK)

d.rounded_rectangle((1180, 475, W - 90, 725), 18, fill=(235, 242, 252), outline=MB, width=4)
d.text((1215, 505), "asmdef でコンパイル時に守る", font=f(34), fill=MB)
d.text((1215, 568), "KillChord.Domain.asmdef などで\n逆向きの using を書くと\nコンパイルエラーになる。", font=f(29), fill=INK)
im.save(os.path.join(OUT, "dependency_rules.png"))

# 4. reverse_call.png
im, d = new("5-3. 逆向きに呼びたいとき（3ステップ）")
steps = [
    ("1", "呼びたい側 (Application)\nに interface を置く", PU),
    ("2", "下の層 (InfraStructure)\nがそれを実装する", MB),
    ("3", "Composition が\n実装を作って注入する", (120, 100, 180)),
]
for i, (n, txt, col) in enumerate(steps):
    x = 80 + i * 600
    d.rounded_rectangle((x, 155, x + 560, 275), 16, fill=CARD, outline=col, width=4)
    d.ellipse((x + 22, 182, x + 86, 246), fill=col)
    ctext(d, x + 54, 196, n, f(34), CARD)
    d.text((x + 105, 182), txt, font=f(27), fill=INK)

code(d, 80, 310, W - 160, [
    "// 2.Application：約束だけを置く",
    "public interface IMissionPreviewProvider",
    "{",
    "    bool TryGetPreview(MissionId missionId, out string mainMissionText, ...);",
    "}",
    "",
    "// 5.InfraStructure：実装する",
    "public sealed class MissionDefinitionRepository : ScriptableObjectRepositoryBase<...>, IMissionPreviewProvider",
    "{",
    "    public bool TryGetPreview(MissionId missionId, out string mainMissionText, ...) { ... }",
    "}",
], 26, hl={1, 7})
ctext(d, W / 2, 775, "Application は interface しか知らないので、データの置き場が変わっても困らない", f(32), ACC)
im.save(os.path.join(OUT, "reverse_call.png"))

# 5. module_and_roles.png
im, d = new("5-4. モジュール間 と 5-5. クラスの役割")
d.rounded_rectangle((80, 145, W - 80, 235), 14, fill=(235, 242, 252), outline=MB, width=3)
d.text((115, 168), "5-4. 別モジュール（プレイヤー・ミッション・スキル等）に依存するのは Adaptor 層だけ（解決は Composition）", font=f(29), fill=INK)

roles = [
    ("Domain", "Entity / ValueObject", "変わる class（メソッド変更）/ 不変 struct", PU),
    ("Application", "Factory / IRepository", "インスタンス生成 / Repository の約束", PU),
    ("Adaptor", "Presenter / Controller / DTO", "表示渡し(クエリ) / 処理実行(コマンド) / ref struct", ACC),
    ("View", "ViewModel / Signal / Spawner / Config", "ReactiveProperty / イベントバス / 生成 / 設定", MB),
    ("InfraStructure", "Asset / Repository", "入力用 ScriptableObject / 取得の実装", MB),
    ("Composition", "Initializer / Container", "初期化と DI / サービスを公開", (120, 100, 180)),
]
for i, (lay, r, desc, col) in enumerate(roles):
    y = 258 + i * 74
    d.rounded_rectangle((80, y, W - 80, y + 64), 10, fill=CARD, outline=(218, 222, 230), width=2)
    d.text((110, y + 16), lay, font=f(28), fill=col)
    d.text((370, y + 16), r, font=f(28), fill=INK)
    d.text((980, y + 16), desc, font=f(27), fill=MUTE)

d.rounded_rectangle((80, 718, W - 80, 815), 14, fill=(253, 240, 232), outline=PU, width=3)
d.text((115, 748), "クエリとコマンド: Presenter=表示更新、Controller=UseCase に処理を任せるクラスのみに命名（CG-041）", font=f(29), fill=PU)
im.save(os.path.join(OUT, "module_and_roles.png"))

# 6. summary.png
im, d = new("まとめ と 第5章の演習")
d.rounded_rectangle((80, 165, 960, 770), 18, fill=(235, 242, 252), outline=ACC, width=4)
ctext(d, 520, 198, "この章のまとめ", f(44), ACC)
sums = [
    "1.Domain〜6.Composition の 6 層＋0.Utility",
    "名前空間はフォルダ構成をそのまま写す (CG-040)",
    "Domain は無依存。asmdef で逆参照を禁止",
    "逆向きは interface＋実装＋Composition で DI",
    "他モジュール参照は Adaptor 層だけ",
]
for i, s in enumerate(sums):
    d.text((120, 295 + i * 84), "・" + s, font=f(30), fill=INK)

d.rounded_rectangle((1000, 165, W - 80, 770), 18, fill=(253, 240, 232), outline=PU, width=4)
ctext(d, 1420, 198, "✍ 演習（10分）: 置き場所クイズ", f(40), PU)
qs = [
    "1. 敵の残り HP を表す値オブジェクト",
    "2. HP バーの表示を持つ ViewModel",
    "3. 敵のパラメータを入力する SO",
    "4. 敵撃破時の処理を呼ぶ Controller",
    "5. 敵モジュールを ServiceLocator に登録",
]
for i, q in enumerate(qs):
    d.text((1040, 295 + i * 84), q, font=f(30), fill=INK)
im.save(os.path.join(OUT, "summary.png"))

# 7. credit.png
im, d = new()
ctext(d, W / 2, 300, "ご視聴ありがとうございました", f(72), INK)
ctext(d, W / 2, 470, "VOICEVOX:四国めたん / VOICEVOX:ずんだもん", f(44), MUTE)
ctext(d, W / 2, 560, "制作: Symphony Kill Chord 開発チーム", f(36), MUTE)
im.save(os.path.join(OUT, "credit.png"))
print("Generated assets in", OUT)
