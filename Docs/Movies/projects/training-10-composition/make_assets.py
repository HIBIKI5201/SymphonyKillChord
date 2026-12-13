"""PRG-10 第10章 Compositionと初期化 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "第10章 Compositionと初期化", accent=ACC, strict=True)

# 1. 01_title.png
deck.title_slide(
    "01_title.png",
    "第10章 Compositionと初期化",
    "決定論的な初期化順・逆順 Dispose (LIFO)・コンストラクタ DI と Partitura",
)

# 2. 02_why_not_awake_start.png
c = deck.new_slide("なぜ Unity の Awake / Start 任せにしないのか", "02_why_not_awake_start.png")
warnings = [
    ("① 実行順が非決定的", "どの GameObject の Awake が先に動くか保証されず、未初期化アクセスによる NullReferenceException のレースコンディションが起きる。"),
    ("② Script Execution Order 破綻", "設定画面に何十個も手動登録すると順序がプロジェクト設定に隠蔽され、コードを読んでも初期化順が追えなくなる。"),
    ("③ 非同期初期化と相性が悪い", "Awake は同期メソッドのため、Addressables やセーブデータの UniTask 非同期ロード完了を待ってから次へ進む制御ができない。"),
    ("④ 終了時の破棄順も制御不能", "OnDestroy の呼ばれる順も不定になるため、依存先が先に破棄されて終了時に参照エラーが起きる。"),
]
for idx, (wh, wb) in enumerate(warnings):
    x = 80 + (idx % 2) * 900
    y = 165 + (idx // 2) * 330
    c.box((x, y, x + 860, y + 300), radius=18, fill=(253, 240, 232), outline=COLORS["NG"], width=4)
    c.text((x + 32, y + 26), wh, size=34, fill=COLORS["NG"], max_w=796)
    c.wrapped_text(x + 32, y + 92, wb, size=27, fill=COLORS["INK"], max_w=796, line_spacing=1.45, safe_y=y + 288)
deck.save(c, "02_why_not_awake_start.png")

# 3. 03_initializer_lifecycle.png
c = deck.new_slide("Initializer の 4 フェーズと Order による実行順制御", "03_initializer_lifecycle.png")
phases = [
    ("1. 生成 (Construct)", "具象を new するだけ\n副作用は起こさない"),
    ("2. 注入 (Inject/Wire)", "コンストラクタ引数や\nBind で依存を繋ぐ"),
    ("3. 初期化 (Initialize)", "データ読込・初期表示\n必要時は UniTask 待機"),
    ("4. 終了・破棄 (Dispose)", "Shutdown ＆ Dispose\n生成と逆順に解放"),
]
for i, (ph, pb) in enumerate(phases):
    x = 80 + i * 450
    c.box((x, 155, x + 410, 395), radius=16, fill=(235, 242, 252), outline=COLORS["MB"], width=3)
    c.ctext(x + 205, 185, ph, size=28, fill=COLORS["MB"])
    c.wrapped_text(x + 24, 255, pb, size=24, fill=COLORS["INK"], max_w=362, line_spacing=1.4, safe_y=385)
    if i < 3:
        c.ctext(x + 430, 258, "→", size=32, fill=COLORS["INK"])

c.box((80, 445, 1840, 815), radius=18, fill=COLORS["CARD"], outline=ACC, width=4)
c.text((120, 475), "IOrderedInitializer（Order 番号）による決定論的な昇順初期化 / 降順（LIFO）破棄", size=32, fill=ACC)
c.box((140, 555, 1780, 650), radius=12, fill=(235, 246, 240), outline=COLORS["OK"], width=3)
c.ctext(960, 585, "初期化（Order 昇順）:   Core (0)  →  Audio (10)  →  Score (20)  →  UI (30)", size=30, fill=COLORS["OK"])
c.box((140, 680, 1780, 775), radius=12, fill=(253, 240, 232), outline=COLORS["PU"], width=3)
c.ctext(960, 710, "破棄・解放（降順 LIFO）:  UI (30)  →  Score (20)  →  Audio (10)  →  Core (0)", size=30, fill=COLORS["PU"])
deck.save(c, "03_initializer_lifecycle.png")

# 4. 04_di_vs_partitura.png
deck.table_slide(
    "04_di_vs_partitura.png",
    "Container（コンストラクタ DI）vs ServiceLocator（Partitura）",
    ["比較項目", "コンストラクタ DI（第一選択）", "Partitura（限定使用）"],
    [
        ["基本方針", "原則すべての依存関係に使う標準方式", "シーン跨ぎ Persistent 基盤（Audio 等）限定"],
        ["依存の可視性", "コンストラクタを見れば一目瞭然", "内部で Get すると隠れた依存になる"],
        ["テスト容易性", "テスト時にモックを直接渡せて容易", "登録状態の影響を受けやすい"],
        ["禁止ルール", "Composition 以外での具象 new 禁止", "Domain / App 内での Partitura.Get<T>() 厳禁"],
    ],
    col_ratios=[0.20, 0.40, 0.40],
    note=("鉄則", "6.Composition の Initializer だけで Partitura.Get<IAudio>() を呼び、下位層へコンストラクタ DI で渡す"),
)

# 5. 05_composition_antipatterns.png
deck.bullets_slide(
    "05_composition_antipatterns.png",
    "Composition 層に「書いてはいけないこと」4 選",
    [
        ("① ビジネスロジック・状態計算", "コンボ倍率やダメージ計算を書かない（1.Domain / 2.Application の仕事）"),
        ("② Update() でのゲーム進行", "毎フレーム進行を直書きしない（行うなら Tick への委譲のみ）"),
        ("③ UI の見た目調整・演出", "TMP_Text の色変更や演出を書かない（4.View の仕事）"),
        ("④ 構成切替以外の if 分岐", "許される分岐は「開発時はモック・本番時は実実装を注入」など構成切替のみ"),
    ],
    lead="全 6 層を参照できる特権レイヤーだからこそ、God Class 化を防ぐ",
)

# 6. 06_code_initializer_init.png
deck.code_slide(
    "06_code_initializer_init.png",
    "TrainingSampleInitializer 発展形①：フェーズ分離と初期化",
    [
        "public void Initialize()",
        "{",
        "    if (_isInitialized) return; // 二重初期化ガード",
        "    _isInitialized = true;",
        "    // Phase 1 & 2: 生成と注入（順に Stack へ登録）",
        "    var repo = new InMemoryTrainingScoreRepository(_configAsset);",
        "    var useCase = new AddScoreUseCase(entity, repo);",
        "    var viewModel = new TrainingScoreViewModel();",
        "    _disposables.Push(viewModel);",
        "    // Phase 3: View バインド ＆ 初期表示同期",
        "    _scoreView.Bind(viewModel, controller);",
        "}",
    ],
    notes=[
        ("冪等ガード", "_isInitialized で二重実行を確実に防止"),
        ("Stack 登録", "生成と同時に _disposables.Push() へ積む", COLORS["OK"]),
        ("Bind 分離", "準備がすべて整ってから View と接続", COLORS["TEAL"]),
    ],
    hl={2, 8, 10},
)

# 7. 07_code_initializer_dispose.png
deck.code_slide(
    "07_code_initializer_dispose.png",
    "TrainingSampleInitializer 発展形②：Stack による逆順破棄",
    [
        "public void Dispose()",
        "{",
        "    if (_isDisposed) return; // 二重破棄の冪等ガード",
        "    _isDisposed = true;",
        "    // 1. 最初に View の購読を解除",
        "    _scoreView.Unbind();",
        "    // 2. Stack から LIFO（生成の逆順）で Dispose",
        "    while (_disposables.Count > 0)",
        "    {",
        "        _disposables.Pop().Dispose();",
        "    }",
        "}",
        "private void OnDestroy() => Dispose();",
    ],
    notes=[
        ("_isDisposed ガード", "OnDestroy と明示呼出の両方で安全に 1 回動作"),
        ("Unbind 先行", "先に View を外してから内部モデルを破棄", COLORS["OK"]),
        ("LIFO 逆順破棄", "最後に積んだものから先に確実に解放", COLORS["PURPLE"]),
    ],
    hl={2, 5, 9},
)

# 8. 08_exercise_guide.png
deck.table_slide(
    "08_exercise_guide.png",
    "実践演習：新しい依存を追加して初期化順・破棄順を確認",
    ["項目", "内容"],
    [
        ["前提状態", "feature/training/<名前>、TrainingSandbox.unity、Clear on Play オン"],
        ["手順① 契約・実装", "2.Application に ITrainingScoreLogger、5.Infra に UnityDebugScoreLogger を作成"],
        ["手順② UseCase 注入", "AddScoreUseCase コンストラクタで受取、スコア加算時にログを出力"],
        ["手順③ Push 順制御", "Initializer で logger 生成 → Push(logger) → AddScoreUseCase に注入"],
        ["手順④ 逆順ログ検証", "View Unbind → [ViewModel] Disposed → [Logger] Disposed の逆順を確認"],
        ["完了条件", "初期化〜LIFO 破棄順序を確認後、同ブランチへローカルコミット"],
    ],
    col_ratios=[0.24, 0.76],
)

# 9. 09_summary_quiz.png
deck.compare_slide(
    "09_summary_quiz.png",
    "第10章 まとめ と 確認クイズ",
    {
        "title": "第10章のまとめ",
        "color": ACC,
        "bg": (253, 240, 232),
        "lines": [
            "Awake/Start 任せをやめ 4 フェーズで決定論的に初期化",
            "Stack<IDisposable> で生成と逆順（LIFO）の安全破棄を実現",
            "原則コンストラクタ DI。Partitura.Get は Composition 境界のみ",
            "Composition 層へビジネスロジックや UI 演出を持ち込まない",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["MB"],
        "bg": (235, 242, 252),
        "lines": [
            "PD（Notion）第10章末の確認クイズ 15 問に挑戦する",
            "4 フェーズと Order 昇順 / LIFO 降順の意味を整理",
            "次回 PRG-11: 第11章 データの入口: InfraStructure",
            "ScriptableObject 変換とランタイム汚染防止を解説！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
