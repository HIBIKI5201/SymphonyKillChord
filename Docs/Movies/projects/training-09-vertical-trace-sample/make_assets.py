"""PRG-09 第9章 1つの機能を縦に追う（研修専用サンプル・全6レイヤー貫通）動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "第9章 1つの機能を縦に追う", accent=ACC, strict=True)

# 1. 01_title.png
deck.title_slide(
    "01_title.png",
    "第9章 1つの機能を縦に追う",
    "研修専用サンプル・全6レイヤー貫通（ボタン押下から UI 更新まで完全トレース）",
)

# 2. 02_sample_overview.png
deck.table_slide(
    "02_sample_overview.png",
    "今回追う機能：リズムスキル発動 ＆ スコア加算",
    ["項目", "設定・動作概要"],
    [
        ["配置フォルダ", "Assets/Training/Scripts/Sample/（0.Utility〜6.Composition）"],
        ["名前空間（CG-040）", "KillChord.Training.Sample.<Layer>"],
        ["実行シーン", "Assets/Training/Scenes/TrainingSandbox.unity"],
        ["一連の動作", "スキル押下 → ランク倍率×コンボ倍率で計算 → 保存 → TextMeshPro 更新"],
        ["設計の特徴", "2.Application 層（UseCase）を含め全 6 レイヤーを 1 本道で貫通"],
    ],
    col_ratios=[0.26, 0.74],
)

# 3. 03_full_6layer_flow.png
c = deck.new_slide("ボタン押下 〜 UI 更新までの全 6 層データフロー", "03_full_6layer_flow.png")
c.box((80, 150, 1840, 235), radius=14, fill=(245, 238, 252), outline=COLORS["PURPLE"], width=3)
c.ctext(960, 174, "裏方：6.Composition（TrainingSampleInitializer）が全 6 層の具象を生成＆コンストラクタ DI", size=30, fill=COLORS["PURPLE"])

cols = [
    ("行き① 入力", "4.View\nTrainingScoreView\n(ボタン押下)", COLORS["TEAL"]),
    ("行き② 受付", "3.Adaptor\nScoreController\n(2行委譲のみ)", ACC),
    ("司令塔", "2.Application\nAddScoreUseCase\n(6ステップ統括)", COLORS["MB"]),
    ("帰り① 変換", "3.Adaptor\nScorePresenter\n(ref struct DTO)", ACC),
    ("帰り② 反映", "4.View\nViewModel → View\n(R3 TMP 更新)", COLORS["TEAL"]),
]
for i, (tag, label, col) in enumerate(cols):
    x = 80 + i * 355
    c.box((x, 265, x + 325, 515), radius=16, fill=COLORS["CARD"], outline=col, width=4)
    c.ctext(x + 162, 285, tag, size=24, fill=col)
    c.ctext(x + 162, 345, label, size=26, fill=COLORS["INK"])
    if i < 4:
        c.ctext(x + 340, 372, "→", size=32, fill=COLORS["INK"])

c.box((280, 565, 920, 795), radius=16, fill=(235, 246, 240), outline=COLORS["OK"], width=4)
c.ctext(600, 595, "1.Domain（純粋ルール）", size=32, fill=COLORS["OK"])
c.ctext(600, 655, "ScorePoint / ScoreEntity / Calculator\n（UnityEngine 非依存）", size=26, fill=COLORS["INK"])

c.box((1000, 565, 1640, 795), radius=16, fill=(235, 246, 250), outline=COLORS["TEAL"], width=4)
c.ctext(1320, 595, "5.InfraStructure（データ入口）", size=32, fill=COLORS["TEAL"])
c.ctext(1320, 655, "ConfigAsset / InMemoryRepository\n（ITrainingScoreRepository 実装）", size=26, fill=COLORS["INK"])

c.ctext(960, 520, "↑ UseCase が Domain を計算し Repository へ保存 ↓", size=26, fill=COLORS["MB"])
deck.save(c, "03_full_6layer_flow.png")

# 4. 04_layer1_domain.png
c = deck.new_slide("Layer 1：1.Domain（VO・Entity・static Calculator）", "04_layer1_domain.png")
d_cards = [
    ("① ScorePoint (VO)", "readonly struct で不変条件を保護。\n負の値なら例外を投げ「負のスコアは存在しない」を保証。", [
        "public readonly struct ScorePoint",
        "{",
        "    public int Value { get; }",
        "    public ScorePoint(int v)",
        "    {",
        "        if (v < 0) throw new Arg...;",
        "        Value = v;",
        "    }",
        "}",
    ], COLORS["OK"]),
    ("② TrainingScoreEntity", "TotalScore と ComboCount の状態と遷移（ApplyScoreGain）を保持。public set は禁止（CG-051）。", [
        "public sealed class TrainingScoreEntity",
        "{",
        "    public int TotalScore { get; private set; }",
        "    public int ComboCount { get; private set; }",
        "    public void ApplyScoreGain(ScorePoint p)",
        "    {",
        "        TotalScore += p.Value;",
        "        ComboCount++;",
        "    }",
        "}",
    ], ACC),
    ("③ TrainingScoreCalculator", "状態を持たない static 純粋関数。\n同一入力に常に同一出力を返し、高速単体テストが可能。", [
        "public static class TrainingScoreCalculator",
        "{",
        "    public static ScorePoint Calculate(",
        "        int basePt, float rankMult, int combo)",
        "    {",
        "        int total = (int)(basePt * rankMult);",
        "        return new ScorePoint(total);",
        "    }",
        "}",
    ], COLORS["MB"]),
]
for idx, (head, desc, lines, col) in enumerate(d_cards):
    x = 80 + idx * 600
    c.box((x, 150, x + 560, 345), radius=16, fill=COLORS["CARD"], outline=col, width=3)
    c.text((x + 24, y := 170), head, size=30, fill=col, max_w=512)
    c.wrapped_text(x + 24, 224, desc, size=23, fill=COLORS["INK"], max_w=512, safe_y=338)
    c.code(x, 365, 560, lines, size=21)
deck.save(c, "04_layer1_domain.png")

# 5. 05_layer2_application.png
deck.code_slide(
    "05_layer2_application.png",
    "Layer 2：2.Application（司令塔 AddScoreUseCase）",
    [
        "public AddScoreResult Execute(SkillRank rank)",
        "{",
        "    // ① 入力検証・現在状態チェック",
        "    float mult = _repository.GetRankMultiplier(rank); // ② 倍率取得",
        "    ScorePoint gain = TrainingScoreCalculator.Calculate(// ③ 純粋計算",
        "        _repository.GetBasePoint(), mult, _entity.ComboCount);",
        "    _entity.ApplyScoreGain(gain);                      // ④ Entity 更新",
        "    _repository.SaveScore(_entity.TotalScore);         // ⑤ 保存",
        "    return new AddScoreResult(_entity.TotalScore, _entity.ComboCount); // ⑥",
        "}",
    ],
    notes=[
        ("手順の司令塔", "1 アクションの流れが 10 数行で読める"),
        ("ScriptableObject 非依存", "ITrainingScoreRepository 契約のみ参照", COLORS["OK"]),
        ("軽量戻り値 struct", "AddScoreResult (readonly struct)", COLORS["TEAL"]),
    ],
    source_path="Assets/Training/Scripts/Sample/2.Application/AddScoreUseCase.cs",
    hl={3, 4, 6, 7, 8},
)

# 6. 06_layer3_adaptor.png
deck.code_slide(
    "06_layer3_adaptor.png",
    "Layer 3：3.Adaptor（Controller / Presenter / DTO）",
    [
        "// CG-041：ロジック 0 行の受付・委譲専用（2 行のみ）",
        "public void OnSkillActivated(SkillRank rank)",
        "{",
        "    AddScoreResult result = _addScoreUseCase.Execute(rank);",
        "    _presenter.Present(in result);",
        "}",
        "",
        "// Presenter → readonly ref struct DTO → IViewModel 契約",
        "public void Present(in AddScoreResult result)",
        "{",
        "    var dto = new TrainingScoreDto(result.Total, result.Combo);",
        "    _viewModel.Apply(in dto); // Zero-Alloc ＋ DIP",
        "}",
    ],
    notes=[
        ("Controller (CG-041)", "UseCase 呼び出しと Presenter 引き渡しのみ"),
        ("readonly ref struct", "ヒープ確保ゼロで View 層へ値受け渡し", COLORS["OK"]),
        ("ITrainingScoreViewModel", "View の具象を知らず契約へ通知（DIP）", COLORS["TEAL"]),
    ],
    hl={3, 4, 10, 11},
)

# 7. 07_layer4_5_view_infra.png
deck.compare_slide(
    "07_layer4_5_view_infra.png",
    "Layer 4：4.View ＆ Layer 5：5.InfraStructure",
    {
        "title": "4.View（ViewModel ＆ View）",
        "color": COLORS["TEAL"],
        "bg": (235, 246, 250),
        "lines": [
            "TrainingScoreViewModel が ITrainingScoreViewModel を実装",
            "内部 ReactiveProperty<int> を ReadOnlyReactiveProperty で公開",
            "TrainingScoreView が R3 を購読し TextMeshPro を更新",
            "OnDestroy で Unbind() ＋ _disposables.Dispose() でリーク防止",
        ],
    },
    {
        "title": "5.InfraStructure（Asset ＆ Repository）",
        "color": COLORS["MB"],
        "bg": (235, 242, 252),
        "lines": [
            "TrainingScoreConfigAsset (ScriptableObject) で倍率を保持",
            "フィールドは [SerializeField] private で完全読み取り専用",
            "InMemoryTrainingScoreRepository が ITrainingScoreRepository を実装",
            "Asset → VO 変換で Domain へ Unity 依存を一切漏らさない",
        ],
    },
)

# 8. 08_layer6_and_why_usecase.png
deck.bullets_slide(
    "08_layer6_and_why_usecase.png",
    "6.Composition の役割 ＆ Application 層を挟む 4 メリット",
    [
        ("6.Composition：TrainingSampleInitializer", "起動時に全 6 層の具象クラスを new して DI 注入。終了時 OnDestroy で Unbind ＋ Dispose"),
        ("① 手順の 1 か所集約", "入力検証→取得→計算→更新→保存の 1 アクション手順が 20 行以内で把握できる"),
        ("② 複数の入口から再利用", "UI ボタン・デバッグコマンド・自動テストから同じ UseCase をコピペなしで呼べる"),
        ("③④ 差し替え＆高速テスト", "保存先を JSON/クラウドに変えても UseCase 無修正。EditMode 単体テストで数 ms 検証"),
    ],
)

# 9. 09_exercise_guide.png
deck.table_slide(
    "09_exercise_guide.png",
    "実践演習：「コンボリセット機能」を全 6 レイヤー貫通で追加",
    ["対象レイヤー", "実装内容・確認ポイント"],
    [
        ["前提状態", "feature/training/<名前>、TrainingSandbox.unity でボタン3回→3 COMBO確認"],
        ["1.Domain", "TrainingScoreEntity に ResetCombo() を追加（スコア維持・コンボ 0 化）"],
        ["2.Application / 3.Adaptor", "ResetComboUseCase を新規作成し、Controller に OnResetCombo() を追加"],
        ["4.View", "TrainingScoreView へリセットボタン紐付け＋OnDestroy での Unbind 解除"],
        ["5.InfraStructure", "設定取得・保存変更が不要なため既存のまま維持（「不要な理由」を 1 行メモ）"],
        ["6.Composition / 完了", "Initializer で生成＆注入。View に Domain using 0行・0 COMBO 確認後コミット"],
    ],
    col_ratios=[0.26, 0.74],
)

# 10. 10_summary_quiz.png
deck.compare_slide(
    "10_summary_quiz.png",
    "第9章 まとめ と 確認クイズ",
    {
        "title": "第9章のまとめ",
        "color": ACC,
        "bg": (253, 240, 232),
        "lines": [
            "1 機能は View→Controller→UseCase→Domain/Infra→Presenter→View",
            "UseCase を挟むことで再利用・テスト容易性・保存差し替えを獲得",
            "Controller は CG-041 準拠で委譲のみ・DTO は readonly ref struct",
            "Composition が全 6 層の組み立てと OnDestroy 後片付けを一手に担う",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["MB"],
        "bg": (235, 242, 252),
        "lines": [
            "PD（Notion）第9章末の確認クイズ 15 問に挑戦する",
            "全 6 層貫通のデータフローを自分の言葉で辿れるようにする",
            "次回 PRG-10: 第10章 Composition と初期化",
            "Awake/Start 任せにしない 4 フェーズ初期化と LIFO 破棄を解説！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
