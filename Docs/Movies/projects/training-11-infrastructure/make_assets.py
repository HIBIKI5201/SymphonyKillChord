"""PRG-11 第11章 データの入口：InfraStructure 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["teal"]
deck = SlideDeck(OUT, "第11章 データの入口：InfraStructure", accent=ACC, strict=True)

# 1. 01_title.png
deck.title_slide(
    "01_title.png",
    "第11章 データの入口：InfraStructure",
    "Asset→Domain 変換・[SerializeReference]・Repository・ランタイム汚染防止",
)

# 2. 02_asset_to_domain.png
c = deck.new_slide("なぜ Domain は ScriptableObject を知ってはいけないのか", "02_asset_to_domain.png")
reasons = [
    ("① Unity 非依存＆テスト", "ScriptableObject は UnityEngine 型。\n切り離すことで純粋 C# の高速テストを維持できる。"),
    ("② 取得元の差し替え自由", "将来の取得元が JSON・Addressables・API に変わっても Infra の変更だけで済む。"),
    ("③ 編集用と不変型の分離", "Inspector で編集しやすい構造と、ロジックで安全な不変 VO 構造を分けられる。"),
]
for i, (rh, rb) in enumerate(reasons):
    x = 80 + i * 600
    c.box((x, 165, x + 560, 445), radius=16, fill=(235, 246, 250), outline=ACC, width=3)
    c.text((x + 28, 195), rh, size=32, fill=ACC, max_w=504)
    c.wrapped_text(x + 28, 260, rb, size=26, fill=COLORS["INK"], max_w=504, line_spacing=1.45, safe_y=435)

c.box((80, 495, 1840, 815), radius=18, fill=COLORS["CARD"], outline=COLORS["MB"], width=3)
c.text((120, 525), "境界変換フロー（Unity 依存を 5.InfraStructure で食い止める）", size=32, fill=COLORS["MB"])
flow = ["ScriptableObject\n(ConfigAsset)", "5.InfraStructure\n(InMemoryRepo)", "1.Domain VO\n(ScoreConfigSnapshot)", "2.Application\n(AddScoreUseCase)"]
for i, box_lbl in enumerate(flow):
    bx = 120 + i * 430
    col = COLORS["OK"] if i == 2 else ACC
    c.box((bx, 605, bx + 360, 765), radius=14, fill=(235, 242, 252), outline=col, width=3)
    c.ctext(bx + 180, 650, box_lbl, size=25, fill=col)
    if i < 3:
        c.ctext(bx + 395, 665, "→", size=36, fill=COLORS["INK"])
deck.save(c, "02_asset_to_domain.png")

# 3. 03_serialize_reference.png
deck.code_slide(
    "03_serialize_reference.png",
    "[SerializeReference] と [SubclassSelector] の多態データ設計",
    [
        "public interface ISkillBonusData { }",
        "[Serializable] public sealed class FlatBonusData : ISkillBonusData { ... }",
        "[Serializable] public sealed class HighComboBonusData : ISkillBonusData { ... }",
        "",
        "public sealed class PolymorphicBonusConfigAsset : ScriptableObject",
        "{",
        "    [SerializeReference, SubclassSelector]",
        "    private ISkillBonusData _bonusData;",
        "}",
    ],
    notes=[
        ("① [Serializable] 必須", "具象データクラスへの付与忘れに注意", COLORS["NG"]),
        ("② リネーム時 [MovedFrom]", "クラス名・名前空間移動時の参照切れを防止"),
        ("③ ロジック混入禁止", "設定データ表現のみに留め計算や遷移は書かない", COLORS["OK"]),
    ],
    hl={1, 2, 6, 7},
)

# 4. 04_repository_rules.png
deck.table_slide(
    "04_repository_rules.png",
    "Repository の責務と配置の鉄則",
    ["観点", "ルール・許可事項 / 禁止事項"],
    [
        ["契約の配置（2.Application）", "ITrainingScoreRepository インターフェースを配置（DIP）"],
        ["実装の配置（5.InfraStructure）", "InMemoryTrainingScoreRepository 等を配置・Unity/SO 参照可"],
        ["注入（6.Composition）", "Initializer で具象を生成し UseCase へコンストラクタ DI"],
        ["書いてよいこと（OK）", "アセット・ファイル読込、Domain VO への変換、セーブ/ロード、メモリ保持"],
        ["書いてはいけないこと（NG）", "コンボ・ダメージ等のビジネスロジック、TMP_Text 等 View の更新"],
    ],
    col_ratios=[0.32, 0.68],
)

# 5. 05_runtime_pollution.png
deck.compare_slide(
    "05_runtime_pollution.png",
    "危険！ScriptableObject の「ランタイム汚染」と防止 3 鉄則",
    {
        "title": "NG：Play 中に SO 値を直接書き換え",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "Play 終了後も変更値が .asset ファイルに残留する",
            "意図しないマスタ変更として Git 差分が汚れる",
            "次回再生時に前回の状態が引き継がれる再現不能バグ",
            "同一 SO を参照する全オブジェクトへ変更が波及",
        ],
    },
    {
        "title": "OK：ランタイム汚染防止の 3 鉄則",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "鉄則①：[SerializeField] private で完全 Read-Only 化（Setter 禁止）",
            "鉄則②：可変スコア等は Entity か Repository の通常フィールドに保持",
            "鉄則③：複数パラメータは readonly struct (VO) にコピーして渡す",
        ],
    },
)

# 6. 06_code_snapshot_asset.png
deck.code_slide(
    "06_code_snapshot_asset.png",
    "研修サンプル①：ScoreConfigSnapshot ＆ ConfigAsset",
    [
        "// 1.Domain：純粋 C# 不変スナップショット",
        "public readonly struct ScoreConfigSnapshot",
        "{",
        "    public int BasePoint { get; }",
        "    public ScoreConfigSnapshot(int basePoint) => BasePoint = basePoint;",
        "}",
        "// 5.InfraStructure：Read-Only ScriptableObject ＆ 防御ガード",
        "public sealed class TrainingScoreConfigAsset : ScriptableObject",
        "{",
        "    [SerializeField] private int _basePoint = 100;",
        "    [SerializeField] private float[] _rankMultipliers = { 1f, 1.5f };",
        "    public int BasePoint => _basePoint; // Setter 絶対なし",
        "    public float GetMultiplierByRank(int rank) =>",
        "        _rankMultipliers.Length == 0 ? 1f : _rankMultipliers[Mathf.Clamp(rank, 0, _rankMultipliers.Length - 1)];",
        "}",
    ],
    hl={1, 9, 11, 13},
)

# 7. 07_code_repository.png
deck.code_slide(
    "07_code_repository.png",
    "研修サンプル②：InMemoryTrainingScoreRepository",
    [
        "public sealed class InMemoryTrainingScoreRepository : ITrainingScoreRepository",
        "{",
        "    private readonly TrainingScoreConfigAsset _configAsset;",
        "    private int _savedTotalScore; // 可変状態は Repository 自身に保持",
        "",
        "    public InMemoryTrainingScoreRepository(TrainingScoreConfigAsset asset)",
        "        => _configAsset = asset;",
        "",
        "    public ScoreConfigSnapshot GetScoreConfig()",
        "        => new ScoreConfigSnapshot(_configAsset.BasePoint);",
        "",
        "    public void SaveScore(int totalScore) => _savedTotalScore = totalScore;",
        "}",
    ],
    notes=[
        ("Asset → VO 変換", "GetScoreConfig() で純粋構造体に詰替えて返す"),
        ("ランタイム汚染ゼロ", "書き換わる値は Asset でなく通常フィールドへ", COLORS["OK"]),
    ],
    hl={3, 9, 11},
)

# 8. 08_swap_benefit.png
deck.compare_slide(
    "08_swap_benefit.png",
    "Repository 差し替えの威力（InMemory → JSON）",
    {
        "title": "変更が必要な 2 レイヤーだけ",
        "color": ACC,
        "bg": (235, 246, 250),
        "lines": [
            "5.InfraStructure: JsonTrainingScoreRepository を新設",
            "6.Composition: Initializer の注入先を 1 行切替",
            "契約（ITrainingScoreRepository）は一切変更なし",
        ],
    },
    {
        "title": "1 行も変更不要な 4 レイヤー",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "1.Domain（Calculator / Entity / VO）：無修正",
            "2.Application（AddScoreUseCase）：無修正",
            "3.Adaptor（Controller / Presenter）：無修正",
            "4.View（ViewModel / View）：無修正",
        ],
    },
)

# 9. 09_exercise_guide.png
deck.table_slide(
    "09_exercise_guide.png",
    "実践演習：ボーナス倍率設定を追加し Repository 経由で渡す",
    ["項目", "内容"],
    [
        ["前提状態", "feature/training/<名前>、TrainingSandbox.unity、ConfigAsset 割当済み"],
        ["手順① Asset", "TrainingScoreConfigAsset に _perfectBonusMultiplier = 1.5f（Setter 厳禁）追加"],
        ["手順② 契約", "2.Application の ITrainingScoreRepository に GetPerfectBonusMultiplier() 追加"],
        ["手順③ 実装", "InMemoryTrainingScoreRepository で Asset 値を返すよう実装"],
        ["手順④ UseCase", "AddScoreUseCase で倍率乗算して Calculator へ渡す"],
        ["手順⑤ 検証", "Inspector で 2.0 変更→2倍動作＆終了後にランタイム汚染ゼロを確認しコミット"],
    ],
    col_ratios=[0.22, 0.78],
)

# 10. 10_summary_quiz.png
deck.compare_slide(
    "10_summary_quiz.png",
    "第11章 まとめ と 確認クイズ",
    {
        "title": "第11章のまとめ",
        "color": ACC,
        "bg": (235, 246, 250),
        "lines": [
            "ScriptableObject は 5.InfraStructure 境界で VO へ変換",
            "[SerializeReference] ＋ [SubclassSelector] で多態データ対応",
            "Repository は読込・変換・保存のみ（ロジック・UI 禁止）",
            "Read-Only 運用を徹底しランタイム汚染をゼロに抑える",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第11章末の確認クイズ 15 問に挑戦する",
            "ランタイム汚染の 3 大リスクと防止策を再確認",
            "次回 PRG-12: 第12章 SymphonyFramework",
            "自動初期化と 6 モジュールの使い分けを解説！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
