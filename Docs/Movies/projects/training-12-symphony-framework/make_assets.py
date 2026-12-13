"""PRG-12 第12章 SymphonyFramework 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["purple"]
deck = SlideDeck(OUT, "第12章 SymphonyFramework", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "第12章 SymphonyFramework",
    "SymphonyFramework 7.x 基礎と主要 6 モジュールの使い分け",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. 自動初期化（Orchestrator）と static Facade・常時ルール",
        "2. 主要 6 モジュールの役割と SKC での使い分け",
        "3. Partitura・Fermata の実践パターンと Debug ツール",
        "4. 7.x 命名ルール・公式解説動画と演習のポイント",
    ],
)

# 3. 12-1_orchestrator_facade.png
deck.compare_slide(
    "12-1_orchestrator_facade.png",
    "自動初期化（Orchestrator）と static Facade",
    {
        "title": "OK：完全自動起動 ＋ 静的 Facade",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "Orchestrator が RuntimeInitializeOnLoadMethod で自動起動",
            "終了時は登録と逆順（LIFO）で自動破棄",
            "公開 API は static Facade（Partitura.Register(...)）で直接呼出",
        ],
    },
    {
        "title": "NG：手動 Bootstrap や new / .Instance",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "Bootstrap 用 GameObject や初期化専用シーンの手動作成",
            "多重初期化による破損・初期化順ズレを誘発する",
            "new Partitura() や Partitura.Instance の呼び出しは不可",
        ],
    },
)

# 4. 12-2_always_rules.png
deck.bullets_slide(
    "12-2_always_rules.png",
    "SymphonyFramework 利用時の常時厳守 5 ルール",
    [
        ("① パッケージ本体・生成 Enum を手動編集しない", "Packages/symphonyframework/ を触らず、拡張コードは必ず Assets/ 配下に書く"),
        ("② internal 設定型はコード参照しない", "SceneLoadConfig 等は Inspector または Project Settings から設定する"),
        ("③ Register と Unregister は必ず同一オーナーで対", "登録したクラス自身の OnDestroy / Dispose で確実に解除する"),
        ("④ Runtime asmdef は .Editor を絶対参照しない", "SymphonyFramework（必要時のみ .Enum）のみ参照可能"),
        ("⑤ UnityEngine 同名型の衝突回避", "Awaitable / Logger / VisualElement 等は using エイリアスや global:: で区別"),
    ],
)

# 5. 12-3_six_modules.png
deck.table_slide(
    "12-3_six_modules.png",
    "主要 6 モジュールの役割と SKC での使い分け",
    ["モジュール名", "責務・用途", "SKC での運用注意点"],
    [
        ["Partitura", "Service Locator / DI 補助", "CG-058（静的シングルトン禁止）の受け皿"],
        ["Attacca", "単一シーン非同期遷移", "タイトル → メニュー等の単独シーン切替"],
        ["Suite", "複数シーン一括ブロック管理", "インゲーム等で依存順に一括ロード/破棄"],
        ["Manuscript", "型安全セーブデータ管理", "Infra 層で DTO 変換して渡す（Domain 直渡し禁止）"],
        ["Sonority", "汎用オーディオ管理", "本編楽曲/拍同期は CRIWARE 専任！二重実装厳禁"],
        ["Fermata", "カテゴリー別独立ポーズ", "Time.timeScale=0 を使わずポーズ追従待機を実現"],
    ],
    col_ratios=[0.18, 0.34, 0.48],
)

# 6. 12-4_partitura_code.png
deck.code_slide(
    "12-4_partitura_code.png",
    "Partitura：登録・取得・解除の対（ペア）実装",
    [
        "// 登録（Scene 限定 or シーン跨ぎ Persistent）",
        "Partitura.Register(this, ServiceLifetimeEnum.Scene);",
        "",
        "// 取得①：必須依存（Composition 層のみ CG-056）",
        "var svc = ServiceLookup.GetOrNull<ITrainingScoreService>();",
        "// 取得②：任意依存（あってもなくても動く場合）",
        "if (Partitura.TryGet<ITrainingScoreService>(out var opt)) { ... }",
        "",
        "// 解除：同じオーナーの OnDestroy / Dispose で必須",
        "Partitura.Unregister<ITrainingScoreService>();",
    ],
    notes=[
        ("ライフタイム選択", "シーン内のみなら Scene、常駐は Persistent"),
        ("登録と解除はペア", "解除忘れはリーク・MissingReference の原因", COLORS["NG"]),
    ],
    hl={1, 4, 6, 9},
)

# 7. 12-5_fermata_code.png
deck.code_slide(
    "12-5_fermata_code.png",
    "Fermata：カテゴリー別ポーズとポーズ追従待機",
    [
        "// Time.timeScale = 0 は UI アニメーションまで止めるため避ける",
        "Fermata.Pause(PauseCategoryEnum.InGame);",
        "Fermata.Resume(PauseCategoryEnum.InGame);",
        "",
        "// ポーズ中はカウント停止、解除後に残時間のみ消化して完了",
        "await Fermata.Delay(",
        "    PauseCategoryEnum.InGame,",
        "    TimeSpan.FromSeconds(3),",
        "    _cts.Token);",
    ],
    notes=[
        ("カテゴリー独立", "InGame のみ止め UI や BGM を止めない", COLORS["OK"]),
        ("Fermata.Delay", "ポーズ中にカウントが進む進行バグを防止", COLORS["TEAL"]),
    ],
    hl={1, 2, 5, 6, 7},
)

# 8. 12-6_debugger_and_naming.png
deck.table_slide(
    "12-6_debugger_and_naming.png",
    "Debug ツール・公式仕様書・7.x 命名ルール",
    ["機能 / 項目", "概要・ルール"],
    [
        ["HUD / Logger / StopWatch", "FPS・ポーズ/登録サービス表示、LogKindEnum＋CG-080、高精度区間計測"],
        ["公式オフライン仕様書", "Unity 上部 Window > SymphonyFramework > Documentation で閲覧可"],
        ["7.0.0 名前空間統一", "小文字始まり SymphonyFramework へ統一（音楽用語モジュール名へ移行）"],
        ["6.x 旧名（[Obsolete]）", "ServiceLocator / SceneLoader / PauseManager は 8.0.0 削除予定・使用厳禁"],
        ["移行支援コマンド", "既存コードの置換には Tools > SymphonyFramework > Migrate 6.x Names"],
    ],
    col_ratios=[0.28, 0.72],
)

# 9. 12-7_exercise_and_videos.png
deck.bullets_slide(
    "12-7_exercise_and_videos.png",
    "演習ミッション ＆ 公式解説動画（#0〜#7）",
    [
        ("前提ブランチ / シーン", "feature/training/<名前>（develop マージ厳禁）/ TrainingSandbox.unity"),
        ("演習A：Partitura 対実装", "ITrainingScoreService の Register・TryGet・Unregister をペアで実装・検証"),
        ("演習B：Fermata 動作検証", "Pキーで Pause/Resume し、3秒 Delay が停止＆再開する様子を HUD で確認"),
        ("公式解説動画（#0〜#7）", "社内ポータルの各回動画も合わせて視聴し、実エディタ操作を確認"),
    ],
)

# 10. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：SymphonyFramework 7.x 4 つの鉄則",
    [
        "① Orchestrator 自動起動 ＆ static Facade を守り、手動 Bootstrap・new/.Instance 禁止",
        "② 6 モジュールを責務で使い分け、本編楽曲と拍同期は CRIWARE 専任（二重実装厳禁）",
        "③ Partitura は Register/Unregister を完全対にし、Fermata でポーズ追従待機を実装",
        "④ 7.x 新 API に統一し、迷ったら推測せず Editor 内 Documentation で確認する",
    ],
)

deck.credit_slide()
deck.verify_all()
