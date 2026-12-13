"""PRG-04 第4章 設計で使う C# の道具①：抽象化・継承・DI 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "第4章 抽象化・継承・DI", accent=ACC, strict=True)

# 1. slide_01_title.png
deck.title_slide(
    "slide_01_title.png",
    "第4章 設計で使う C# の道具①",
    "interface(CG-036)・継承より合成・DI・シングルトン禁止(CG-058)・Entity(CG-051)",
)

# 2. slide_02_interface_cg036.png
deck.code_slide(
    "slide_02_interface_cg036.png",
    "interface：契約の定義と命名ルール（CG-036）",
    [
        "// 良い例（CG-036：先頭に必ず大文字 I を付ける）",
        "public interface IRotationOutput",
        "{",
        "    void Output(float deltaAngleDegrees);",
        "}",
        "",
        "// 差し替え例①：本番（Transform を回転）",
        "public sealed class TransformRotationOutput : IRotationOutput { ... }",
        "",
        "// 差し替え例②：テスト・検証（ログ出力のみ）",
        "public sealed class MockRotationOutput : IRotationOutput { ... }",
        "",
        "// 悪い例（NG）：I が先頭にない",
        "// public interface RotationOutputInterface { ... }",
    ],
    notes=[
        ("契約＝コンセント差し込み口", "実装の中身を知らなくても、契約さえ合えば部品を差し替えられる"),
        ("CG-036：接頭辞 I 必須", "IRotationOutput / IScoreRepository / IAudioPlayer 等", COLORS["OK"]),
        ("層間連携の要", "Application・Adaptor が View・Infra へアクセスする際の窓になる"),
    ],
    hl={1, 7, 10},
)

# 3. slide_03_composition_vs_inherit.png
deck.table_slide(
    "slide_03_composition_vs_inherit.png",
    "abstract・sealed と「継承より合成・interface 優先」",
    ["観点", "interface / 合成（最優先）", "abstract / 継承（限定使用）"],
    [
        ["関係性", "Can-Do（できること）／ Has-A（部品として持つ）", "Is-A（一種である）"],
        ["多重性", "interface はいくつでも複数実装できる", "クラス継承は単一継承のみ（1 親まで）"],
        ["結合度", "低い（契約だけ知っていれば差し替え可能）", "高い（親の修正が全子クラスに波及する）"],
        ["使いどころ", "異なる層・用途間の抽象化と差し替え全般", "厳密に共通の骨格＋状態ガードを共有するとき"],
    ],
    col_ratios=[0.18, 0.42, 0.40],
    note=("重要ルール", "継承しない具象クラスには必ず sealed を付与する（意図しない破壊防止 ＋ JIT/IL2CPP 最適化）"),
)

# 4. slide_04_di_concept.png
deck.compare_slide(
    "slide_04_di_concept.png",
    "DI（コンストラクタ注入）と依存性逆転の入口",
    {
        "title": "NG：クラス内で直接 new（強結合）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "RotatorController 内で new TransformRotationOutput()",
            "本番実装にベタ書きで依存して差し替え不能",
            "テスト時にも Transform が必須になってしまう",
            "上位層・外側都合に内側ロジックが振り回される",
        ],
    },
    {
        "title": "OK：コンストラクタ注入（DI）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "コントローラは IRotationOutput 型をコンストラクタで受取",
            "Composition 層が具象クラスを new して外から注入",
            "呼び出し側は契約（interface）だけ知っていればよい",
            "本番とモックを 1 行のコード変更もなく切り替え可能",
        ],
    },
    footer="具象の組み立て（new）は 6.Composition 層に集約する",
)

# 5. slide_05_no_singleton.png
c = deck.new_slide("静的シングルトン禁止（CG-058）の 4 つの理由", "slide_05_no_singleton.png")
c.code(80, 150, 1760, [
    "// CG-058 原則禁止：どこからでも参照できるグローバル状態",
    "public static GameManager Instance { get; private set; }  // NG!",
], size=30, hl={1})
reasons = [
    ("① 依存関係が見えなくなる", "コンストラクタ引数に現れないため、クラスを読むだけでは何に依存しているか把握できない。"),
    ("② テスト・モック差し替えが困難", "グローバルな固定インスタンスを直接参照するため、テスト用のモックに入れ替えられない。"),
    ("③ 初期化順バグの温床", "Awake の非保証な実行順に依存し、未初期化アクセスによる NullReferenceException を招く。"),
    ("④ 状態残留によるリトライバグ", "シーン遷移やリトライ後も static 状態が残り、前回の残滓が次のプレイへ混入する。"),
]
for idx, (rh, rb) in enumerate(reasons):
    x = 80 + (idx % 2) * 900
    y = 335 + (idx // 2) * 245
    c.box((x, y, x + 860, y + 220), radius=16, fill=(253, 240, 232), outline=COLORS["NG"], width=3)
    c.text((x + 28, y + 20), rh, size=32, fill=COLORS["NG"], max_w=804)
    c.wrapped_text(x + 28, y + 76, rb, size=25, fill=COLORS["INK"], max_w=804, line_spacing=1.4, safe_y=y + 210)
deck.save(c, "slide_05_no_singleton.png")

# 6. slide_06_vo_and_entity.png
deck.compare_slide(
    "slide_06_vo_and_entity.png",
    "値オブジェクト（readonly struct）と Entity（CG-051）",
    {
        "title": "値オブジェクト（Value Object）",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "値の組み合わせそのもので同一性を判断する",
            "例：RotationSpeed / ダメージ量 / 座標",
            "public readonly struct で作成し生成後不変にする",
            "スタック配置が効きやすく GC Alloc も抑制できる",
        ],
    },
    {
        "title": "Entity と public set 禁止（CG-051）",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "ID で識別し、時間経過とともに状態が変化する",
            "例：TrainingRotatorEntity / プレイヤー / 敵",
            "CG-051：プロパティの public set は絶対禁止！",
            "private set にし Advance() 等で検証しつつ変更する",
        ],
    },
)

# 7. slide_07_code_walkthrough.png
deck.code_slide(
    "slide_07_code_walkthrough.png",
    "研修専用コード例（KillChord.Training.Sample）",
    [
        "public interface IRotationOutput { void Output(float deltaAngle); }",
        "",
        "public abstract class AbstractTrainingOutput : IRotationOutput",
        "{",
        "    public int CallCount { get; private set; } // CG-051",
        "    public void Output(float deltaAngle)",
        "    {",
        "        if (float.IsNaN(deltaAngle)) return; // 共通ガード",
        "        CallCount++;",
        "        OnOutput(deltaAngle);",
        "    }",
        "    protected abstract void OnOutput(float deltaAngle);",
        "}",
        "public sealed class RotatorController",
        "{   public RotatorController(TrainingRotatorEntity e, IRotationOutput o) { ... } }",
    ],
    notes=[
        ("AbstractTrainingOutput", "共通カウントと NaN ガードを集約", COLORS["TEAL"]),
        ("2 種の sealed 実装", "TransformRotationOutput と MockRotationOutput"),
        ("コンストラクタ DI", "RotatorController は抽象だけを受取る", COLORS["OK"]),
    ],
    source_path="Assets/Training/Scripts/Basics/Starters/Ch04/（要約）",
    hl={0, 4, 14},
)

# 8. slide_08_handson_state.png
deck.table_slide(
    "slide_08_handson_state.png",
    "実践演習の前提状態 ＆ 実装ステップ",
    ["項目", "内容"],
    [
        ["前提ブランチ", "feature/training/<自分の名前>（第0章から継続）"],
        ["シーン", "Assets/Training/Scenes/Basics/Ch04_AbstractionAndDI.unity"],
        ["作成先 / 参考", "Workspace/Ch04/ に作成（Starters/Ch04/ を参考に実装）"],
        ["ステップ①", "IRotationOutput・RotationSpeed・TrainingRotatorEntity（CG-051）を実装"],
        ["ステップ②", "TransformRotationOutput と MockRotationOutput（sealed）を実装"],
        ["ステップ③", "RotatorController と簡易 Composition 役 TrainingRotatorEntryPoint を作成"],
    ],
    col_ratios=[0.22, 0.78],
)

# 9. slide_09_mock_swap_demo.png
deck.compare_slide(
    "slide_09_mock_swap_demo.png",
    "動作確認：_useMock 切り替えで無変更差し替え",
    {
        "title": "_useMock = false（本番実装）",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "EntryPoint が TransformRotationOutput を生成して DI",
            "Play すると TrainingCube が滑らかに回転する",
            "RotatorController は Transform を一切知らない",
        ],
    },
    {
        "title": "_useMock = true（モック実装）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "EntryPoint が MockRotationOutput を生成して DI",
            "RotatorController を 1 行も変えずに差し替え完了",
            "Console に [MockRotationOutput] ログが出力される",
        ],
    },
    footer="完了条件：両モードの切替確認後、同ブランチへローカルコミット",
)

# 10. slide_10_quiz_summary.png
deck.compare_slide(
    "slide_10_quiz_summary.png",
    "第4章 まとめ と 確認クイズ",
    {
        "title": "第4章のまとめ",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "interface で契約を分離し接頭辞 I を付ける（CG-036）",
            "継承より合成・interface を優先し具象には sealed を付与",
            "静的シングルトン禁止（CG-058）→ コンストラクタ注入 DI",
            "Entity は public set 禁止（CG-051）で安全に状態管理",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第4章末の確認クイズ 15 問に挑戦する",
            "CG-036 / CG-051 / CG-058 の理由まで自分の言葉で整理",
            "次回 PRG-05: 第5章 設計で使う C# の道具②",
            "非同期処理（async/await）と Awaiter 系列を解説！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
