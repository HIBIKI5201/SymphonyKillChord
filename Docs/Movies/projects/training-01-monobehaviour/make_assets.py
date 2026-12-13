"""PRG-01 第1章 MonoBehaviour を知る 動画素材（assets/ のスライド画像）を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "第1章 MonoBehaviour を知る", accent=ACC, strict=True)

# 1. slide_01_title.png
deck.title_slide(
    "slide_01_title.png",
    "第1章 MonoBehaviour を知る",
    "GameObject/Component・ライフサイクル・プロジェクト規約・OnDestroy",
)

# 2. slide_02_go_component.png
c = deck.new_slide("GameObject と Component の関係", "slide_02_go_component.png")
c.box((80, 165, 1080, 815), radius=18, fill=COLORS["CARD"], outline=ACC, width=4)
c.text((120, 195), "GameObject ＝ 座標だけを持つ空の入れ物", size=34, fill=ACC)
comps = [
    ("Transform（必須・全 GameObject に必ず 1 つ）", COLORS["OK"], (235, 246, 240)),
    ("MeshFilter / MeshRenderer（3D モデル描画）", COLORS["INK"], (242, 244, 248)),
    ("Collider / Rigidbody（当たり判定・物理演算）", COLORS["INK"], (242, 244, 248)),
    ("自作 MonoBehaviour スクリプト（C# ロジック窓口）", ACC, (235, 242, 252)),
]
for i, (label, col, bg) in enumerate(comps):
    y = 275 + i * 125
    c.box((120, y, 1040, y + 102), radius=14, fill=bg, outline=col, width=2)
    c.text((150, y + 32), label, size=28, fill=col, max_w=860)

c.box((1120, 165, 1840, 815), radius=18, fill=(235, 242, 252), outline=ACC, width=4)
c.ctext(1480, 230, "MonoBehaviour の正体", size=38, fill=ACC)
c.wrapped_text(
    1160, 320,
    "Unity エンジン（C++ ネイティブ層）と\n自作 C# コードをつなぐ\n\n「窓口・アダプター」",
    size=34, fill=COLORS["INK"], max_w=640, line_spacing=1.45, safe_y=620,
)
c.box((1160, 610, 1800, 775), radius=14, fill=COLORS["CARD"], outline=COLORS["PU"], width=3)
c.wrapped_text(
    1190, 635,
    "C++ 側の実体と紐づいて動くため、new ではなく AddComponent / Inspector アタッチで生成する。",
    size=25, fill=COLORS["PU"], max_w=580, safe_y=765,
)
deck.save(c, "slide_02_go_component.png")

# 3. slide_03_lifecycle.png
c = deck.new_slide("MonoBehaviour のライフサイクル（単一オブジェクト内）", "slide_03_lifecycle.png")
phases = [
    ("① 初期化フェーズ", ACC, (235, 242, 252), [
        ("Awake()", "生成直後に1回。自分自身の初期化"),
        ("OnEnable()", "有効化のたびに毎回呼ばれる"),
        ("Start()", "全Awake後・初回フレーム前に1回"),
    ]),
    ("② 実行ループ", COLORS["OK"], (235, 246, 240), [
        ("Update()", "毎フレーム（可変FPS）。入力・演出"),
        ("FixedUpdate()", "固定間隔 0.02秒。物理演算専用"),
    ]),
    ("③ 終了・破棄フェーズ", COLORS["PU"], (253, 240, 232), [
        ("OnDisable()", "無効化・破棄直前に毎回呼ばれる"),
        ("OnDestroy()", "オブジェクト破棄時に1回だけ実行"),
    ]),
]
for idx, (title, col, bg, items) in enumerate(phases):
    x = 80 + idx * 600
    c.box((x, 165, x + 550, 675), radius=18, fill=bg, outline=col, width=4)
    c.ctext(x + 275, 198, title, size=34, fill=col)
    for j, (fn, desc) in enumerate(items):
        fy = 275 + j * 125
        c.box((x + 28, fy, x + 522, fy + 106), radius=12, fill=COLORS["CARD"], outline=col, width=2)
        c.text((x + 48, fy + 14), fn, size=28, fill=col)
        c.wrapped_text(x + 48, fy + 56, desc, size=22, fill=COLORS["INK"], max_w=454, safe_y=fy + 102)
    if idx < 2:
        c.ctext(x + 575, 400, "→", size=42, fill=COLORS["INK"])

c.box((80, 710, 1840, 825), radius=14, fill=COLORS["CARD"], outline=ACC, width=3)
c.ctext(960, 745, "重要：チェック ON/OFF 時は OnDisable / OnEnable のみが呼ばれ、Awake / Start は再実行されない", size=30, fill=ACC)
deck.save(c, "slide_03_lifecycle.png")

# 4. slide_04_execution_order.png
deck.compare_slide(
    "slide_04_execution_order.png",
    "超重要：別オブジェクト間の Awake 実行順は「非保証」",
    {
        "title": "失敗パターン（NG）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "Cube A の Awake() で Cube B のデータを参照",
            "Hierarchy の上にある順に呼ばれる保証はない",
            "B の Awake() が未完了なら NullReferenceException",
            "環境やビルドで順番が変わり再現しにくいバグになる",
        ],
    },
    {
        "title": "回避策（OK）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "回避策①：自己の初期化は Awake、他オブジェクト参照は Start",
            "全オブジェクトの Awake 完了後に Start が実行される",
            "回避策②：第10章の Composition 層で初期化順を明示制御",
            "初期化順に依存しない疎結合な注入（DI）設計にする",
        ],
    },
    footer="別 GameObject 間の Awake 順序には絶対に依存しない",
)

# 5. slide_05_update_fixed.png
deck.table_slide(
    "slide_05_update_fixed.png",
    "Update と FixedUpdate の使い分け",
    ["観点", "Update", "FixedUpdate"],
    [
        ["実行間隔", "毎フレーム（端末の FPS により可変）", "固定間隔（デフォルト 0.02秒 / 50Hz）"],
        ["使う時間係数", "Time.deltaTime を必ず乗算する", "Time.fixedDeltaTime を使用する"],
        ["主な用途", "キー・マウス入力受付、カメラ、通常回転", "Rigidbody を使った物理演算（AddForce 等）"],
        ["注意点", "deltaTime を忘れると FPS で速度が変わる", "GetKeyDown 等の瞬間入力は取りこぼすため NG"],
    ],
    col_ratios=[0.20, 0.40, 0.40],
)

# 6. slide_06_guidelines.png
c = deck.new_slide("プロジェクト規約 4つの鉄則（PD正本 / CodeGuidelines.md）", "slide_06_guidelines.png")
rules = [
    ("① [SerializeField] + private", "public フィールドは原則禁止。\nInspector 公開しつつ外部クラスからの直接書き換えを防ぐ。", ACC),
    ("② [Tooltip(\"...\")] 必須（CG-027）", "SerializeField を付けた全フィールドに意味・単位を明記し、デザイナーや他メンバーが迷わないようにする。", COLORS["TEAL"]),
    ("③ _camelCase 命名（CG-030）", "private フィールドは先頭にアンダースコア（例: _rotationSpeed）。ローカル変数と一目で区別できる。", COLORS["PURPLE"]),
    ("④ [AddComponentMenu(...)] 必須（CG-073）", "全 MonoBehaviour に付与（例: KillChord/Training/Rotator）。コンポーネント追加メニューを階層整理する。", COLORS["PU"]),
]
for idx, (title, desc, col) in enumerate(rules):
    x = 80 + (idx % 2) * 900
    y = 165 + (idx // 2) * 330
    c.box((x, y, x + 860, y + 300), radius=18, fill=COLORS["CARD"], outline=col, width=4)
    c.text((x + 32, y + 26), title, size=34, fill=col, max_w=796)
    c.wrapped_text(x + 32, y + 95, desc, size=28, fill=COLORS["INK"], max_w=796, line_spacing=1.45, safe_y=y + 285)
deck.save(c, "slide_06_guidelines.png")

# 7. slide_07_ondestroy.png
deck.compare_slide(
    "slide_07_ondestroy.png",
    "OnDestroy での後片付けを忘れると？",
    {
        "title": "Unity が自動解放しない 4 対象",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "C# イベント購読の解除（-= を忘れて残り続ける）",
            "IDisposable / R3 ReactiveProperty の Dispose()",
            "CancellationTokenSource の Cancel() と Dispose()",
            "new Material / new Texture2D 等の動的生成リソース",
        ],
    },
    {
        "title": "放置したときのリスク（NG）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "シーン遷移後に消えた UI 等へアクセスし事故発生",
            "MissingReferenceException の多発",
            "メモリが回収されず解放不能なリークが蓄積",
            "Android 実機でのメモリ圧迫・アプリ強制終了",
        ],
    },
    footer="確保・購読したものは OnDestroy で確実に解除・解放する",
)

# 8. slide_08_rotator_code.png
deck.code_slide(
    "slide_08_rotator_code.png",
    "研修専用コード例：KillChord.Training.Sample.Rotator",
    [
        "[AddComponentMenu(\"KillChord/Training/Rotator\")] // CG-073",
        "public sealed class Rotator : MonoBehaviour",
        "{",
        "    [SerializeField, Tooltip(\"1秒あたりの回転速度（度）\")] // CG-027",
        "    private float _rotationSpeed = 90f;   // CG-030",
        "",
        "    private void Awake() => Debug.Log(\"Awake\", this);",
        "    private void Start() => Debug.Log(\"Start\", this);",
        "    private void Update() =>",
        "        transform.Rotate(0f, _rotationSpeed * Time.deltaTime, 0f);",
        "    private void OnDestroy() => Debug.Log(\"OnDestroy\", this);",
        "}",
    ],
    notes=[
        ("CG-073 / CG-027 / CG-030", "属性・Tooltip・_命名をすべて準拠"),
        ("Time.deltaTime 乗算", "フレームレート非依存の回転", COLORS["OK"]),
        ("Debug.Log(..., this)", "ログ選択で Hierarchy を強調表示", COLORS["TEAL"]),
    ],
    source_path="Assets/Training/Scripts/Basics/Workspace/Ch01/Rotator.cs",
    hl={0, 3, 4, 9},
)

# 9. slide_09_handson.png
deck.table_slide(
    "slide_09_handson.png",
    "ハンズオン演習：Rotator 作成＆ライフサイクルログ確認",
    ["項目", "内容"],
    [
        ["前提状態", "feature/training/<名前>、TrainingSandbox.unity、エラー 0 件"],
        ["配置先", "Assets/Training/Scripts/Basics/Workspace/Ch01/Rotator.cs"],
        ["手順① 配置", "Rotator を実装し TrainingCube_A と TrainingCube_B の 2 つにアタッチ"],
        ["手順② 再生確認", "A/B 両方の Awake 完了後に両方の Start が呼ばれることを Console で確認"],
        ["手順③ チェック操作", "Play 中にチェック OFF/ON → OnDisable / OnEnable のみ呼ばれることを確認"],
        ["完了条件", "停止時に OnDisable→OnDestroy を確認し、同ブランチへ [Ch01] Rotator実装 コミット"],
    ],
    col_ratios=[0.22, 0.78],
)

# 10. slide_10_quiz_summary.png
deck.compare_slide(
    "slide_10_quiz_summary.png",
    "第1章 まとめ と 確認クイズ",
    {
        "title": "第1章のまとめ",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "MonoBehaviour は Unity エンジンと C# をつなぐ窓口",
            "別オブジェクト間の Awake 順序は非保証（Start や DI 活用）",
            "規約4点: SerializeField / Tooltip / _命名 / AddComponentMenu",
            "購読や動的生成リソースは OnDestroy で必ず後片付け",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第1章末の確認クイズ 15 問に挑戦する",
            "CG-027 / CG-030 / CG-073 の規約番号も押さえる",
            "次回 PRG-02: 第2章 ピュアクラス",
            "MonoBehaviour を薄く保ち計算を分離する方法を学習！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
