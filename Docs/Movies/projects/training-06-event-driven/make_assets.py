"""PRG-06 第6章 動画素材（assets/ のスライド画像）を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["purple"]
deck = SlideDeck(OUT, "第6章 イベント駆動", accent=ACC, strict=True)

# 1. 01_title.png
deck.title_slide(
    "01_title.png",
    "第6章 設計で使う C# の道具③",
    "イベント駆動（ReactiveProperty / Action / UnityEvent）",
)

# 2. 02_goal_position.png
deck.bullets_slide(
    "02_goal_position.png",
    "本章の到達目標と全体での位置づけ",
    [
        ("① ポーリング監視の問題点と利点", "Update() での毎フレーム監視をやめ、変化時のみ通知する意義を説明できる"),
        ("② 規約 CG-062 に基づく 3 手段使い分け", "R3 ReactiveProperty / C# event Action / UnityEvent を適切に選択できる"),
        ("③ ReadOnlyReactiveProperty による隠蔽", "外部からの不正な書き込みを型レベルで遮断できる"),
        ("④ 確実な購読解除と Dispose", "AddTo / CompositeDisposable / IDisposable でリークと破棄後例外を防ぐ"),
    ],
    footer="Adaptor 層（ViewModel / Presenter）→ View 層の疎結合通知の中核",
)

# 3. 03_polling_vs_event.png
deck.compare_slide(
    "03_polling_vs_event.png",
    "ポーリング（Update 監視） vs イベント駆動（通知駆動）",
    {
        "title": "NG: Update ポーリング監視",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "_scoreText.text = $\"Score: {_model.Score}\";",
            "変化ゼロでも毎秒 60 回文字列を生成",
            "無駄な CPU 負荷と GC スパイクの原因",
            "監視項目が増えるほど Update() が肥大化",
        ],
    },
    {
        "title": "OK: イベント駆動（通知駆動）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "値が変わった瞬間だけ Subscribe 先へ通知",
            "変化がないフレームの更新コストは 0",
            "データ側と表示側の責務を明確に分離",
            "初期表示も購読時コールバックで自動同期",
        ],
    },
)

# 4. 04_three_methods_table.png
deck.table_slide(
    "04_three_methods_table.png",
    "3 つの通知手段の比較",
    ["比較項目", "R3 ReactiveProperty<T>", "C# event Action", "UnityEvent"],
    [
        ["主な用途", "状態・値の継続的な変化通知", "単発の出来事・合図の通知", "Inspector での末端演出接続"],
        ["現在値保持", "あり（.Value）", "なし", "なし"],
        ["初回通知", "Subscribe 時に即 1 回通知", "なし", "なし"],
        ["同値フィルタ", "あり（同値代入は通知しない）", "なし", "なし"],
        ["外部安全性", "ReadOnlyReactiveProperty で保護", "event 修飾子で外部 Invoke 防止", "public 公開になりやすい"],
    ],
    col_ratios=[0.18, 0.30, 0.28, 0.24],
    note=("性能特性", "R3 はゼロアロケーション志向で高速。UnityEvent はリフレクション由来の負荷があり高頻度通知には不向き"),
)

# 5. 05_cg062_rule.png
deck.bullets_slide(
    "05_cg062_rule.png",
    "規約 CG-062 と使い分けの鉄則",
    [
        ("① 状態・値の変化 → R3 ReactiveProperty<T>", "HP・スコア・コンボ数などは最優先。外部公開は ReadOnlyReactiveProperty<T> にする"),
        ("② 値を持たない単発の合図 → event Action / Subject<Unit>", "ボタン押下やマイルストーン達成など、状態の現在値を持たない瞬間通知に使う"),
        ("③ Inspector のノーコード演出接続 → UnityEvent（View 末端のみ）", "SE 再生やパーティクル起動など View 層の末端演出のみに限定する"),
    ],
    lead="CG-062：値の変化を通知する用途では、C# event より R3 ReactiveProperty を優先する",
)

# 6. 06_leak_and_dispose.png
deck.compare_slide(
    "06_leak_and_dispose.png",
    "購読解除忘れの 2 大バグと安全な 3 パターン",
    {
        "title": "NG: 購読解除を忘れると…",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "① メモリリーク：ViewModel が破棄済み View を握り続ける",
            "② MissingReferenceException：消えた UI へ通知が飛びクラッシュ",
            "シーン遷移やオブジェクト破棄のたびにバグが顕在化する",
        ],
    },
    {
        "title": "OK: 確実な購読解除 3 パターン",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "① MonoBehaviour 基本：.AddTo(this) で破棄時に自動解除",
            "② 複数購読一括：CompositeDisposable + OnDestroy で Dispose()",
            "③ 所有側 ViewModel も IDisposable 実装し _score.Dispose()",
        ],
    },
)

# 7. 07_code_viewmodel.png
deck.code_slide(
    "07_code_viewmodel.png",
    "研修サンプル①：TrainingScoreViewModel（Adaptor 層）",
    [
        "public sealed class TrainingScoreViewModel : IDisposable",
        "{",
        "    private readonly ReactiveProperty<int> _score = new(0);",
        "    private readonly ReactiveProperty<int> _combo = new(0);",
        "    private bool _isDisposed;",
        "    public ReadOnlyReactiveProperty<int> Score => _score;",
        "    public ReadOnlyReactiveProperty<int> Combo => _combo;",
        "    public event Action<int> OnMilestoneReached;",
        "    public void Dispose()",
        "    {",
        "        if (_isDisposed) return;",
        "        _isDisposed = true;",
        "        _score.Dispose(); _combo.Dispose(); OnMilestoneReached = null;",
        "    }",
        "}",
    ],
    notes=[
        ("カプセル化", "外部は ReadOnly 公開で書き換え不可", COLORS["OK"]),
        ("単発イベント併用", "1000点到達等は event Action で通知"),
        ("二重破棄ガード", "_isDisposed と Dispose で後片付け", COLORS["OK"]),
    ],
    hl={6, 7, 8, 12, 14},
)

# 8. 08_code_view.png
deck.code_slide(
    "08_code_view.png",
    "研修サンプル②：TrainingScoreView（View 層・Update() ゼロ）",
    [
        "public sealed class TrainingScoreView : MonoBehaviour",
        "{",
        "    private readonly CompositeDisposable _disposables = new();",
        "    private TrainingScoreViewModel _viewModel;",
        "",
        "    public void Bind(TrainingScoreViewModel viewModel)",
        "    {",
        "        _viewModel = viewModel;",
        "        _viewModel.Score.Subscribe(s => UpdateScoreText(s)).AddTo(_disposables);",
        "        _viewModel.Combo.Subscribe(c => UpdateComboText(c)).AddTo(_disposables);",
        "        _viewModel.OnMilestoneReached += PlayMilestoneEffect;",
        "    }",
        "    private void OnDestroy()",
        "    {",
        "        _disposables.Dispose();",
        "        if (_viewModel != null) _viewModel.OnMilestoneReached -= PlayMilestoneEffect;",
        "    }",
        "}",
    ],
    notes=[
        ("Update() が 0 行", "値変化時のみ UI を更新し負荷ゼロ", COLORS["OK"]),
        ("初期値も自動同期", "Subscribe 直後に現在値 0 で 1 回通知"),
        ("破棄後クラッシュ 0", "OnDestroy で R3 も Action も完全解除", COLORS["OK"]),
    ],
    hl={8, 9, 14, 15},
)

# 9. 09_exercise_guide.png
deck.table_slide(
    "09_exercise_guide.png",
    "実践演習：スコア自動更新 ＆ OnDestroy 購読解除",
    ["項目", "内容"],
    [
        ["ブランチ", "feature/training/<自分の名前>（新規作成・develop マージ禁止）"],
        ["シーン", "Assets/Training/Scenes/Basics/Ch06_EventDriven.unity"],
        ["作業場所", "Assets/Training/Scripts/Basics/Workspace/Ch06/ (KillChord.Training.Sample)"],
        ["スターター参考", "Assets/Training/Scripts/Basics/Starters/Ch06/"],
        ["実装課題", "ViewModel / View / EntryPoint を実装し Start で Bind、OnDestroy で Dispose"],
        ["完了条件", "初期値 0 通知・待機中ログ 0・View 削除後の AddScore で例外 0 件を確認"],
    ],
    col_ratios=[0.24, 0.76],
)

# 10. 10_summary_quiz.png
deck.compare_slide(
    "10_summary_quiz.png",
    "第6章 まとめ と 確認クイズ",
    {
        "title": "第6章のまとめ",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "Update ポーリングをやめイベント駆動にする",
            "値変化は CG-062 により ReactiveProperty 優先",
            "外部公開は ReadOnlyReactiveProperty で保護",
            "AddTo / CompositeDisposable / Dispose で解除徹底",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第6章末の確認クイズ 15 問に挑戦",
            "購読解除漏れによる 2 大バグを自分の言葉で確認",
            "次回 PRG-07: 第7章 パフォーマンスと NonAlloc",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
