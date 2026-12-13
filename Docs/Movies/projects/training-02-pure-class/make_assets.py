"""PRG-02 第2章 ピュアクラス 動画素材（assets/ のスライド画像）を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "第2章 ピュアクラス", accent=ACC, strict=True)

# 1. slide_01_title.png
deck.title_slide(
    "slide_01_title.png",
    "第2章 ピュアクラス",
    "MonoBehaviour を継承しないクラス（new vs AddComponent・不変条件と sealed）",
)

# 2. slide_02_new_vs_add.png
deck.table_slide(
    "slide_02_new_vs_add.png",
    "ピュアクラスとは？（new vs AddComponent）",
    ["比較項目", "ピュアクラス（class / struct）", "MonoBehaviour 継承クラス"],
    [
        ["生成方法", "new RotationCalculator(...)", "AddComponent / Instantiate（new 禁止）"],
        ["コンストラクタ", "使える（必須引数を強制可能）", "使えない（Unity ネイティブが生成）"],
        ["シーン / GameObject", "不要（メモリ上で単体動作）", "必須（GameObject にアタッチが必要）"],
        ["実行順序の制御", "開発者が 100% 明示制御", "Unity ライフサイクル（別 GO 間は不定）"],
    ],
    col_ratios=[0.24, 0.38, 0.38],
    note=("なぜ MonoBehaviour を new できないのか", "C++ ネイティブ層の実体と紐づいて動作するため、C# の new だけでは実体を持たず破損する"),
)

# 3. slide_03_three_benefits.png
c = deck.new_slide("なぜピュアクラスを使うのか？ 3つの理由", "slide_03_three_benefits.png")
benefits = [
    ("① Unity 非依存", ACC, (235, 242, 252),
     "using UnityEngine; なしで純粋なゲームルールを書ける。\n見た目と計算が綺麗に分離し、コンストラクタで初期化忘れをコンパイル時に防げる。"),
    ("② テスト容易性", COLORS["OK"], (235, 246, 240),
     "シーン再生も GameObject 配置も不要。\n境界値テストや回帰テストを EditMode の自動単体テストで数ミリ秒で大量実行できる。"),
    ("③ 軽量性（GC 抑制）", COLORS["PU"], (253, 240, 232),
     "特に値を表す readonly struct はヒープ確保（GC Alloc）を抑えられる。\nAndroid 実機のフレームレート安定に直結する。"),
]
for idx, (title, col, bg, desc) in enumerate(benefits):
    x = 80 + idx * 600
    c.box((x, 175, x + 560, 775), radius=18, fill=bg, outline=col, width=4)
    c.ctext(x + 280, 220, title, size=38, fill=col)
    c.wrapped_text(x + 36, 315, desc, size=29, fill=COLORS["INK"], max_w=488, line_spacing=1.55, safe_y=755)
deck.save(c, "slide_03_three_benefits.png")

# 4. slide_04_invariant_sealed.png
deck.compare_slide(
    "slide_04_invariant_sealed.png",
    "不変条件（Invariant）の保護と sealed",
    {
        "title": "不変条件（Invariant）の保護",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "その型が存在する間、常に満たすべき制約ルール",
            "例: NaN / Infinity 禁止、速度は ±3600°/秒以内に制限",
            "コンストラクタという唯一の入口で必ず検証・クランプ",
            "readonly struct で生成後の不正な書き換えを不可能にする",
        ],
    },
    {
        "title": "なぜ具象クラスに sealed を付けるか",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "理由①：意図しない継承による不変条件・前提の破壊を防止",
            "理由②：派生型がないと確定し IL2CPP / JIT 最適化が効く",
            "virtual 呼び出し回避・インライン化で高速動作",
            "継承を設計上許容しないなら原則すべて sealed",
        ],
    },
)

# 5. slide_05_decision_matrix.png
deck.table_slide(
    "slide_05_decision_matrix.png",
    "MonoBehaviour を使う場面 ／ 使わない場面",
    ["責務の種類", "どちらを使うか", "理由"],
    [
        ["Transform 操作・アニメーション・Audio 再生", "MonoBehaviour（薄く）", "Unity エンジン API と直接つながる窓口だから"],
        ["Collider / 入力イベントの受け取り", "MonoBehaviour（薄く）", "Unity の物理・Input コールバックを受けるため"],
        ["Inspector でデザイナー設定値を受け取る", "MonoBehaviour / Config", "アセット・シーン上での数値調整窓口"],
        ["ダメージ・スコア・コンボ・回転量計算", "必ずピュアクラス", "Unity 非依存・不変条件保護・高速テストが可能"],
    ],
    col_ratios=[0.36, 0.28, 0.36],
    note=("合言葉", "「MonoBehaviour は薄く、ピュアクラスを主役に」"),
)

# 6. slide_06_rotation_speed.png
deck.code_slide(
    "slide_06_rotation_speed.png",
    "値オブジェクト：RotationSpeed（readonly struct）",
    [
        "// using UnityEngine; なし！完全ピュア C#",
        "public readonly struct RotationSpeed",
        "{",
        "    public const float MaxDegreesPerSecond = 3600f;",
        "    public float DegreesPerSecond { get; }",
        "",
        "    public RotationSpeed(float degreesPerSecond)",
        "    {",
        "        if (float.IsNaN(degreesPerSecond) || float.IsInfinity(degreesPerSecond))",
        "            throw new ArgumentOutOfRangeException(nameof(degreesPerSecond));",
        "        DegreesPerSecond = Math.Clamp(degreesPerSecond, -MaxDegreesPerSecond, MaxDegreesPerSecond);",
        "    }",
        "",
        "    public RotationSpeed Reversed() => new RotationSpeed(-DegreesPerSecond);",
        "}",
    ],
    notes=[
        ("readonly struct", "軽量な値オブジェクト。外部から変更不可", COLORS["OK"]),
        ("コンストラクタ検証", "NaN/Infinity を弾き、±3600°で安全にクランプ"),
        ("副作用ゼロの反転", "自身を書き換えず新しいインスタンスを返す", COLORS["TEAL"]),
    ],
    source_path="Assets/Training/Scripts/Basics/Workspace/Ch02/RotationSpeed.cs",
    hl={1, 8, 10, 13},
)

# 7. slide_07_rotation_calc.png
deck.code_slide(
    "slide_07_rotation_calc.png",
    "計算ロジック：RotationCalculator（sealed ピュアクラス）",
    [
        "// using UnityEngine; なし！EditMode で即テスト可能",
        "public sealed class RotationCalculator",
        "{",
        "    private RotationSpeed _speed;",
        "    public float TotalRotatedDegrees { get; private set; }",
        "",
        "    public RotationCalculator(RotationSpeed initialSpeed) => _speed = initialSpeed;",
        "",
        "    public float CalculateDeltaAngle(float deltaTime)",
        "    {",
        "        float clampedDelta = Math.Max(0f, deltaTime);",
        "        float deltaAngle = _speed.DegreesPerSecond * clampedDelta;",
        "        TotalRotatedDegrees += deltaAngle;",
        "        return deltaAngle;",
        "    }",
        "    public void ReverseDirection() => _speed = _speed.Reversed();",
        "}",
    ],
    notes=[
        ("sealed ピュアクラス", "意図しない継承を防ぎ最適化も効かせる", COLORS["OK"]),
        ("deltaTime を引数受取", "Time.deltaTime に直依存せず決定論テスト可能", COLORS["TEAL"]),
        ("累積状態も追跡", "TotalRotatedDegrees の検証もシーン不要"),
    ],
    source_path="Assets/Training/Scripts/Basics/Workspace/Ch02/RotationCalculator.cs",
    hl={1, 8, 10},
)

# 8. slide_08_thin_rotator.png
deck.code_slide(
    "slide_08_thin_rotator.png",
    "リファクタリング後：薄い MonoBehaviour（Rotator）",
    [
        "[AddComponentMenu(\"KillChord/Training/Rotator\")]",
        "public sealed class Rotator : MonoBehaviour",
        "{",
        "    [SerializeField, Tooltip(\"1秒あたりの回転速度\")]",
        "    private float _degreesPerSecond = 90f;",
        "    private RotationCalculator _calculator;",
        "",
        "    private void Awake() =>",
        "        _calculator = new RotationCalculator(new RotationSpeed(_degreesPerSecond));",
        "",
        "    private void Update()",
        "    {",
        "        float angle = _calculator.CalculateDeltaAngle(Time.deltaTime);",
        "        transform.Rotate(0f, angle, 0f);",
        "    }",
        "}",
    ],
    notes=[
        ("1. 窓口（Awake）", "Inspector値を RotationSpeed にして new"),
        ("2. 委譲（Update）", "計算はすべて _calculator に丸投げ", COLORS["OK"]),
        ("3. 反映（Transform）", "返ってきた角度を Rotate に渡すだけの薄い層", COLORS["TEAL"]),
    ],
    footer="入力受取 → ピュアクラス委譲 → Transform反映の 3 段構成",
    hl={8, 12, 13},
)

# 9. slide_09_handson.png
deck.table_slide(
    "slide_09_handson.png",
    "ハンズオン演習：Rotator からピュアクラスへ分離",
    ["項目", "内容"],
    [
        ["前提状態", "feature/training/<名前>、TrainingSandbox.unity で第1章完了済み"],
        ["作成先", "Assets/Training/Scripts/Basics/Workspace/Ch02/ に 2 ファイル作成"],
        ["実装①", "RotationSpeed.cs / RotationCalculator.cs（using UnityEngine; 禁止）"],
        ["実装②", "第1章の Rotator.cs を RotationCalculator 委譲型へリファクタリング"],
        ["発展課題", "[ContextMenu(\"Reverse Direction\")] でプレイ中に回転方向反転を確認"],
        ["完了条件", "以前と同じ挙動を確認し、同ブランチへ [Ch02] ピュアクラス分離 でコミット"],
    ],
    col_ratios=[0.22, 0.78],
)

# 10. slide_10_quiz_summary.png
deck.compare_slide(
    "slide_10_quiz_summary.png",
    "第2章 まとめ と 確認クイズ",
    {
        "title": "第2章のまとめ",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "ピュアクラスは Unity非依存・テスト容易・軽量の3拍子",
            "コンストラクタと readonly struct / sealed で不変条件を守る",
            "計算に Time.deltaTime 等を直書きせず引数で受け取る",
            "合言葉：MonoBehaviour は薄く、ピュアクラスを主役に",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第2章末の確認クイズ 15 問を解く",
            "new vs AddComponent・不変条件・sealed 理由を確認",
            "次回 PRG-03: 第3章 なぜ設計を分けるのか",
            "いよいよ 6 レイヤー全体マップが登場！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
