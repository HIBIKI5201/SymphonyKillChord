"""PRG-15 プログラマー実践③ UI Toolkit・UIナビゲーションとMVVM実装 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["teal"]
deck = SlideDeck(OUT, "実践③ UI Toolkit・MVVM", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "UI Toolkit・ナビゲーションとMVVM",
    "PRG-15 / 画面設計・設計監査NG事例・ローカライズ・カメラ連携",
    series="プログラマー実践③",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. UIToolkit 構築フローとインゲーム / アウトゲーム使い分け",
        "2. ゲームパッド・キーボード対応 UI ナビゲーション",
        "3. MVVM 境界と設計監査で見つかった NG 事例",
        "4. ローカライズ・振動・カメラシステムとの連携",
    ],
)

# 3. 15-1_ui_tech_split.png
deck.table_slide(
    "15-1_ui_tech_split.png",
    "インゲーム vs アウトゲーム UI 技術の使い分け",
    ["区分", "対象画面", "技術・設定アセット", "選定理由"],
    [
        ["アウトゲーム", "タイトル/ホーム/作戦/編成/設定", "UI Toolkit (UXML/USS)", "レイアウト・スタイル管理に強い"],
        ["パネル設定", "アウトゲーム共通", "MasterPanelSettings.asset", "画面全体で統一管理"],
        ["インゲーム", "戦闘HUD・ロード・ポーズ", "UGUI (Canvas / TMP)", "高頻度生成・移動・演出に有利"],
    ],
    col_ratios=[0.16, 0.29, 0.27, 0.28],
)

# 4. 15-2_ui_workflow.png
deck.bullets_slide(
    "15-2_ui_workflow.png",
    "UI 構築 7 段階フロー（企画・デザイン・PG連携）",
    [
        ("①仕様確定 → ②ワイヤーフレーム → ③仮配置", "③の段階で UXML 構造・要素名を合意し PG が MVVM 骨格を着手"),
        ("④トンマナ決定 → ⑤デザイン納品", "デザイナーが USS で見た目を更新しても C# 側を壊さない"),
        ("⑥最終配置 → ⑦試遊修正", "構造とロジックを分離しておくことで手戻りを最小化"),
    ],
)

# 5. 15-3_button_3terms.png
deck.table_slide(
    "15-3_button_3terms.png",
    "UI Toolkit ボタン実装の 3 用語とプリセット",
    ["用語", "実装対象", "機能・仕様"],
    [
        ["①見た目", "Button.uss (.btn-skin)", "標準ボタン見た目（200×100px）"],
        ["②アニメーション", "ButtonPulseAnimationManipulator", "選択中 1.1 倍・押下中 0.9 倍"],
        ["③全部（推奨）", "ApplyBasicButtonPreset", "USS＋ナビゲーション＋パルス一括適用"],
    ],
    col_ratios=[0.22, 0.36, 0.42],
    note=("重要", "ButtonPresetExtensions.ApplyBasicButtonPreset の戻り値 IDisposable は必ず破棄する"),
)

# 6. 15-4_ui_navigation_code.png
deck.code_slide(
    "15-4_ui_navigation_code.png",
    "ゲームパッド・キーボード対応 UI ナビゲーション",
    [
        "private readonly CompositeDisposable _disposables = new();",
        "",
        "// USS + ナビゲーション + パルス演出を一括適用",
        "applyButton.ApplyBasicButtonPreset(onClick: HandleApply)",
        "           .AddTo(_disposables);",
        "",
        "// 内部で UINavigationExtensions を利用:",
        "// - MakeNavigable (パッド/キーボードフォーカス)",
        "// - RegisterActivation (決定ボタン/Enter 対応)",
        "",
        "private void OnDestroy() => _disposables.Dispose();",
    ],
    notes=[
        ("リーク防止", "IDisposable を捨てると二重発火・リーク原因", COLORS["NG"]),
        ("統一操作", "マウス・パッド・Enter が同じ導線で動作", COLORS["OK"]),
    ],
    hl={3, 4, 10},
)

# 7. 15-5_mvvm_cqrs.png
deck.compare_slide(
    "15-5_mvvm_cqrs.png",
    "SKC の MVVM 境界：CQRS と DTO の原則",
    {
        "title": "入力・書き込み（Command）",
        "color": ACC,
        "bg": (235, 245, 248),
        "lines": [
            "View（ボタン押下・入力イベント）",
            "→ Controller（操作要求を整形）",
            "→ Application 層ユースケース実行",
            "Controller は UI 部品を直接操作しない",
        ],
    },
    {
        "title": "読み取り・表示（Query）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "Application 層（実行結果）",
            "→ Presenter（DTO 変換）",
            "→ ViewModel（R3 ReactiveProperty）",
            "→ View（購読して画面反映）",
        ],
    },
    footer="層間 DTO は readonly ref struct ＋ in 引数でゼロアロケーション",
)

# 8. 15-6_audit_ng_cases.png
deck.table_slide(
    "15-6_audit_ng_cases.png",
    "設計監査で見つかった UI 肥大化・境界違反 4 事例",
    ["対象クラス", "規模・状況", "境界違反の内容"],
    [
        ["SkillTreeController", "887 行", "Controller が UI Toolkit を直接操作"],
        ["RhythmGuideBarView", "2,107 行", "View と VM が一体化（CG-060超過）"],
        ["HUDEnemyHealthVM", "参照違反", "Camera.main 直参照・具象View操作・破棄漏れ"],
        ["SkillBuildViewModel", "責務混在", "編集・保存ロジックが VM 内に混入"],
    ],
    col_ratios=[0.28, 0.16, 0.56],
)

# 9. 15-7_ok_ng_mvvm.png
deck.compare_slide(
    "15-7_ok_ng_mvvm.png",
    "Before / After：Controller の UI 直操作を分離",
    {
        "title": "Before（NG）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "Controller が root.Q<Button>(\"ApplyBtn\") を取得",
            "SetEnabled(canApply) を直呼び",
            "Controller が UIToolkit に依存しテスト不可",
            "機能追加のたびに肥大化していく",
        ],
    },
    {
        "title": "After（OK）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "Controller は App 層ユースケースを呼ぶだけ",
            "VM が ReactiveProperty<bool> CanApply 公開",
            "View が CanApply を Subscribe して反映",
            "Controller は UI を知らず VM はロジックなし",
        ],
    },
)

# 10. 15-8_localization_tables.png
deck.table_slide(
    "15-8_localization_tables.png",
    "ローカライズ構成（日英 2 言語・4 テーブル）",
    ["テーブル名", "キー数", "命名規則 / 用途"],
    [
        ["UICommon", "172", "ui.<画面>.<項目>（画面共通文言）"],
        ["TutorialSubtitles", "11", "チュートリアル字幕テキスト"],
        ["TutorialPopups", "26", "チュートリアルポップアップ"],
        ["MasterText", "158", "mt. ＋ SHA-256 先頭 16 桁"],
    ],
    col_ratios=[0.28, 0.14, 0.58],
    note=("正本と同期", "正本は Google Drive スプレッドシート。Tools/KillChord/Localization/訳語の正本と同期"),
)

# 11. 15-9_localization_rules.png
deck.bullets_slide(
    "15-9_localization_rules.png",
    "ローカライズ実装の実務注意点",
    [
        ("① 日本語ハードコード禁止", "C#・UXML とも仮実装段階からキー参照・テーブル参照を意識する"),
        ("② 言語選択肢の表記固定", "現在言語に関わらず常に「日本語」「English」固定（戻れなくなる事故防止）"),
        ("③ 動的テキストの再バインド", "言語切替時に最新訳語へ更新されるようテーブル参照で扱う"),
    ],
)

# 12. 15-10_camera_haptics.png
deck.compare_slide(
    "15-10_camera_haptics.png",
    "カメラ・振動システムとの正しい連携",
    {
        "title": "NG：直接参照・直叩き",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "Camera.main.WorldToScreenPoint（CG-072違反）",
            "View / VM から InputSystem 振動を直叩き",
            "設定の「振動オフ」が効きにくい",
        ],
    },
    {
        "title": "OK：専用窓口経由で疎結合",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "CameraSystemView 等から参照を受領",
            "投影計算と View 更新の責務を分離",
            "振動・SE は出力ポート / サービス経由で発行",
        ],
    },
)

# 13. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：UI 実装 4 つの鉄則",
    [
        "1. アウトゲーム＝UI Toolkit ／ インゲーム HUD＝UGUI",
        "2. ApplyBasicButtonPreset の IDisposable は必ず破棄",
        "3. Controller は UI を触らず、VM はロジックを持たない",
        "4. ローカライズ同期・固定表記・Camera.main 禁止（CG-072）",
    ],
)

# 14. credit.png
deck.credit_slide("credit.png")
deck.verify_all()
