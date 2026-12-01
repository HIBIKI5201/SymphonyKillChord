"""第4章の動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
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
ACC = (130, 90, 195)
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
        d.rectangle((0, 116, W, 122), fill=ACC)
        d.text((80, 30), title, font=f(54), fill=INK)
        d.text((W - 490, 46), "第4章 設計で使う C# の道具", font=f(30), fill=MUTE)
    return im, d


def ctext(d, cx, y, t, font, col=INK):
    d.text((cx - d.textlength(t, font=font) / 2, y), t, font=font, fill=col)


def code(d, x, y, w, lines, size=29, hl=None):
    lh = int(size * 1.45)
    h = lh * len(lines) + 44
    d.rounded_rectangle((x, y, x + w, y + h), 16, fill=CODEBG)
    kws = {"public", "interface", "class", "void", "in", "private", "readonly", "struct", "ref", "int", "if", "throw", "new", "var", "bool", "return"}
    for i, line in enumerate(lines):
        yy = y + 22 + i * lh
        if hl and i in hl:
            d.rectangle((x + 6, yy - 4, x + w - 6, yy + lh - 8), fill=(70, 60, 40))
        cx = x + 28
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
d.rectangle((0, 380, W, 390), fill=ACC)
ctext(d, W / 2, 230, "新規メンバー研修", f(60), MUTE)
ctext(d, W / 2, 420, "第4章 設計で使う C# の道具", f(98), INK)
ctext(d, W / 2, 580, "interface / DI / readonly struct / ref struct / 非同期 / ReactiveProperty", f(40), ACC)
im.save(os.path.join(OUT, "title.png"))

# 2. interface_code.png
im, d = new("4-1. interface ― 「できること」の約束")
code(d, 80, 170, 820, [
    "// Adaptor 層にある約束",
    "public interface IComboHudViewModel",
    "{",
    "    void Apply(in ComboDTO dto);",
    "}",
], 30, hl={1})

code(d, 940, 170, 900, [
    "// View 層にある実装",
    "public class ComboHudViewModel : IComboHudViewModel",
    "{",
    "    public ReactiveProperty<int> ComboCount { get; } = new(0);",
    "",
    "    public void Apply(in ComboDTO dto)",
    "    {",
    "        ComboCount.Value = dto.ComboCount;",
    "    }",
    "}",
], 28, hl={1})

d.rounded_rectangle((80, 620, W - 80, 800), 18, fill=CARD, outline=ACC, width=3)
d.text((120, 650), "・使う側は interface だけを知っていれば良い → 中身を差し替えても使う側を直さない", font=f(33), fill=INK)
d.text((120, 718), "・interface の名前は必ず I で始める（CG-036）", font=f(33), fill=ACC)
im.save(os.path.join(OUT, "interface_code.png"))

# 3. di_code.png
im, d = new("4-2. 依存性の注入（DI）")
code(d, 80, 165, 1120, [
    "public class ComboHudPresenter",
    "{",
    "    public ComboHudPresenter(IComboHudViewModel comboHudViewModel)",
    "    {",
    "        _comboHudViewModel = comboHudViewModel;",
    "    }",
    "",
    "    public void Present(int comboCount)",
    "    {",
    "        var dto = new ComboDTO(comboCount);",
    "        _comboHudViewModel.Apply(dto);",
    "    }",
    "",
    "    private readonly IComboHudViewModel _comboHudViewModel;",
    "}",
], 27, hl={2, 4, 13})

d.rounded_rectangle((1240, 170, W - 80, 490), 16, fill=CARD, outline=ACC, width=3)
d.text((1270, 198), "外からコンストラクタで受け取る", font=f(32), fill=ACC)
d.text((1270, 265), "・自分で new しない", font=f(29), fill=INK)
d.text((1270, 325), "・テスト時は偽物を渡せる", font=f(29), fill=INK)
d.text((1270, 385), "・本物を作って渡すのは\n  Composition 層の仕事（第7章）", font=f(28), fill=MUTE)

d.rounded_rectangle((1240, 520, W - 80, 770), 16, fill=(253, 238, 238), outline=NG, width=3)
d.text((1270, 548), "× 静的シングルトン禁止", font=f(32), fill=NG)
d.text((1270, 610), "public static Xxx Instance は\n使わない（CG-058）。\nどこからでも触れて依存が見えなくなる。", font=f(27), fill=INK)
im.save(os.path.join(OUT, "di_code.png"))

# 4. value_object_entity.png
im, d = new("4-3. 値オブジェクト (readonly struct) と Entity")
code(d, 80, 160, 1080, [
    "// 値オブジェクト：作るときにルールを保証・不変",
    "public readonly struct ComboCount : IEquatable<ComboCount>",
    "{",
    "    public ComboCount(int value)",
    "    {",
    "        if (value < 0) throw new ArgumentOutOfRangeException(...);",
    "        Value = value;",
    "    }",
    "    public int Value { get; }",
    "}",
], 26, hl={1, 5})

code(d, 80, 520, 1080, [
    "// Entity（class）：変更は意図が伝わるメソッドで（public set 禁止 CG-051）",
    "public bool IsCompleted => _isCompleted;",
    "public bool Complete()",
    "{",
    "    if (_isCompleted) { return false; }",
    "    _isCompleted = true;",
    "    return true;",
    "}",
], 25, hl={2, 4, 5})

d.rounded_rectangle((1200, 170, W - 80, 750), 18, fill=CARD, outline=PU, width=3)
d.text((1235, 200), "使い分けのポイント", font=f(36), fill=PU)
pts = [
    "単なる int だとマイナスが\n紛れ込んでも気付けない",
    "readonly struct なら\n作った後に書き換えられない",
    "値が変わるときは新しい値を作る\nnew ComboCount(Value + 1)",
    "変わり続ける「もの」は class で\n作り、public set は使わない",
]
for i, p in enumerate(pts):
    d.text((1235, 275 + i * 115), "・" + p, font=f(27), fill=INK)
im.save(os.path.join(OUT, "value_object_entity.png"))

# 5. dto_ref_struct.png
im, d = new("4-4. DTO: readonly ref struct と in")
code(d, 100, 175, 1020, [
    "public readonly ref struct ComboDTO",
    "{",
    "    public ComboDTO(int comboCount)",
    "    {",
    "        ComboCount = comboCount;",
    "    }",
    "",
    "    public int ComboCount { get; }",
    "}",
    "",
    "// 受け取り側（コピーせず読み取り専用）",
    "void Apply(in ComboDTO dto);",
], 30, hl={0, 11})

d.rounded_rectangle((1160, 175, W - 90, 730), 18, fill=CARD, outline=ACC, width=3)
d.text((1195, 210), "DTO（1回運ぶ入れ物）", font=f(36), fill=ACC)
dto_pts = [
    "ref struct はスタック専用",
    "フィールドに保存できない",
    "非同期処理をまたいで\n持ち越せない",
    "「運んだらおしまい」を\nコンパイラが守ってくれる",
    "in を付けてコピーせず\n読み取り専用で渡す",
]
for i, p in enumerate(dto_pts):
    d.text((1195, 285 + i * 86), "・" + p, font=f(28), fill=INK)
im.save(os.path.join(OUT, "dto_ref_struct.png"))

# 6. async_and_r3.png
im, d = new("4-5. 非同期（Task / Awaitable）と 4-6. ReactiveProperty")
d.text((90, 155), "4-5. 非同期の使い分け", font=f(38), fill=ACC)
d.rounded_rectangle((90, 210, W - 90, 265), 10, fill=ACC)
d.text((120, 222), "使う場所", font=f(28), fill=CARD)
d.text((1040, 222), "使う型", font=f(28), fill=CARD)

d.rounded_rectangle((90, 272, W - 90, 345), 10, fill=CARD, outline=(215, 220, 230), width=2)
d.text((120, 294), "Composition 層の初期化（ResourceLoadAsync など）", font=f(30), fill=INK)
d.text((1040, 294), "Unity の Awaitable / Awaitable<T>", font=f(30), fill=MB)

d.rounded_rectangle((90, 355, W - 90, 428), 10, fill=CARD, outline=(215, 220, 230), width=2)
d.text((120, 377), "Application・Adaptor 層のユースケース、シーン遷移 API", font=f(30), fill=INK)
d.text((1040, 377), "Task<T> / ValueTask<T>", font=f(30), fill=PU)
d.text((100, 448), "※ 両方の橋渡しが必要な箇所に限り Application 層でも Awaitable 可", font=f(27), fill=MUTE)

d.text((90, 520), "4-6. 値の変化を知らせる: ReactiveProperty", font=f(38), fill=ACC)
d.rounded_rectangle((90, 578, W - 90, 790), 18, fill=CARD, outline=OK, width=4)
d.text((130, 610), "C# の event より R3 の ReactiveProperty を優先する（CG-062）", font=f(36), fill=OK)
d.text((130, 675), "・ComboHudViewModel.ComboCount のように ViewModel に持たせる", font=f(30), fill=INK)
d.text((130, 725), "・View はこれを Subscribe して、値が変わるたびに表示を更新する", font=f(30), fill=INK)
im.save(os.path.join(OUT, "async_and_r3.png"))

# 7. summary.png
im, d = new("まとめ と 第4章の演習")
tools = [
    ("interface (I...)", "約束だけ定義・差し替え可能"),
    ("DI（コンストラクタ注入）", "外から受け取る・static禁止"),
    ("readonly struct / Entity", "不変の値オブジェクトと制御されたEntity"),
    ("readonly ref struct + in", "1回運ぶ DTO をスタックで安全に渡す"),
    ("Task / Awaitable + R3", "層ごとの非同期と ReactiveProperty"),
]
for i, (k, v) in enumerate(tools):
    y = 165 + i * 95
    d.rounded_rectangle((90, y, 1030, y + 78), 12, fill=CARD, outline=ACC, width=2)
    d.text((120, y + 20), k, font=f(29), fill=ACC)
    d.text((520, y + 20), v, font=f(27), fill=INK)

d.rounded_rectangle((1070, 165, W - 80, 635), 18, fill=(253, 240, 232), outline=PU, width=4)
ctext(d, 1455, 195, "✍ 演習（15分）", f(42), PU)
ex = [
    "第2章の Rotator に次を足す：",
    "1. AngularSpeed (readonly struct)",
    "   を作成（マイナスなら例外）",
    "2. Rotator のコンストラクタで",
    "   AngularSpeed を受け取る",
    "3. IRotationOutput を作り、",
    "   MonoBehaviour 側で実装する",
]
for i, l in enumerate(ex):
    d.text((1105, 270 + i * 50), l, font=f(28), fill=INK)

ctext(d, W / 2, 710, "次の第5章で、これらの道具を置く「6つのレイヤー」を学びます", f(36), ACC)
im.save(os.path.join(OUT, "summary.png"))

# 8. credit.png
im, d = new()
ctext(d, W / 2, 300, "ご視聴ありがとうございました", f(72), INK)
ctext(d, W / 2, 470, "VOICEVOX:四国めたん / VOICEVOX:ずんだもん", f(44), MUTE)
ctext(d, W / 2, 560, "制作: Symphony Kill Chord 開発チーム", f(36), MUTE)
im.save(os.path.join(OUT, "credit.png"))
print("Generated assets in", OUT)
