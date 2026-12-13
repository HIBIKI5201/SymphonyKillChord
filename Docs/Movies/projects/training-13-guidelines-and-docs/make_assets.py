"""PRG-13 第13章 規約とプロジェクトドキュメントの読み方 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "第13章 規約とプロジェクト ドキュメント", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "第13章 規約とドキュメントの読み方",
    "PRG-13 / 唯一の正本ルール(PD)・CodeGuidelines(CG-xxx)・3大設計書・仕様検索",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. 唯一の正本ルール（PD ＝ Notion）とドキュメントの全体像",
        "2. CodeGuidelines（CG-xxx）の頻出重要ルールと AddComponentMenu",
        "3. 3 大設計ドキュメントの引き方（Philosophy / ClassRoles / Examples）",
        "4. Notion PD の 3 ツリー構造・仕様キャッシュ検索と第 13 章演習",
    ],
)

# 3. 13-1_ssot_rule.png
deck.compare_slide(
    "13-1_ssot_rule.png",
    "最重要原則：すべての正本は PD（Notion）",
    {
        "title": "唯一の正本（Single Source of Truth）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "PD（Notion プロジェクト ドキュメント）のみが正本",
            "仕様書・コード規定・設計思想・クラス役割・実装例",
            "差異を見つけたら常に Notion 側を正として判断",
            "口頭メモや Discord 発言だけでの独断実装は NG",
        ],
    },
    {
        "title": "写し（リポジトリ内キャッシュ）",
        "color": ACC,
        "bg": (253, 240, 232),
        "lines": [
            "CodeGuidelines.md / DesignPhilosophy.md",
            "DesignClassRoles.md / DesignExamples.md",
            "Docs/NotionSpecifications（3時間ごと同期）",
            "検索・AI 参照用のコピーとして使い最終確認は Notion",
        ],
    },
)

# 4. 13-2_cg_naming_comments.png
deck.table_slide(
    "13-2_cg_naming_comments.png",
    "CodeGuidelines 頻出ルール①：コメント・命名・順序",
    ["規約番号", "対象", "必須ルール"],
    [
        ["CG-010", "宣言順序", "クラスメンバーの 22 段階宣言順を厳守する"],
        ["CG-020〜028", "コメント / Tooltip", "公開型・メソッドに日本語XML＋「。」。SFにTooltip必須(027)"],
        ["CG-030〜038", "命名規則", "_camelCase / UPPER_SNAKE_CASE / On・Handle / I接頭辞 / Is・Has"],
        ["CG-040", "名前空間", "KillChord.<Layer>.<Scope>.<Feature>（1.〜6. 番号接頭辞は含めない）"],
        ["CG-041", "責務別語尾", "Controller は UseCase 委譲限定（記録なら Recorder 等適切な名前を使う）"],
    ],
    col_ratios=[0.18, 0.22, 0.60],
)

# 5. 13-3_cg_design_unity.png
deck.table_slide(
    "13-3_cg_design_unity.png",
    "CodeGuidelines 頻出ルール②：設計・Unity API・ログ",
    ["規約番号", "禁止事項・推奨事項"],
    [
        ["CG-051 / 054 / 055", "public set 禁止 / 1 行 if・for も波カッコ { } 必須 / 1 ファイル 1 公開型"],
        ["CG-058 / 059 / 061", "静的シングルトン禁止 / Composition 業務ロジック禁止 / 3段以上参照チェーン禁止"],
        ["CG-062", "通知は R3 ReactiveProperty、アニメーションは LitMotion を優先使用"],
        ["CG-070〜073", "SO 読取専用 / Find*・Camera.main 禁止 / [AddComponentMenu] 必須（CI検査+--fix）"],
        ["CG-080 / SKC0016", "ログは $\"[{nameof(ClassName)}] ...\" + this / async void はイベント限定+try-catch"],
    ],
    col_ratios=[0.24, 0.76],
)

# 6. 13-4_three_design_docs.png
deck.table_slide(
    "13-4_three_design_docs.png",
    "3 大設計ドキュメントの役割分担と引き方",
    ["ドキュメント（写し）", "書かれている内容", "引くタイミング"],
    [
        ["DesignPhilosophy.md", "6 レイヤー構造・依存方向ルール・設計原則", "新機能の構成や参照可否に迷ったとき"],
        ["DesignClassRoles.md", "各レイヤーのクラス種別と責務境界", "クラスを新規作成する直前（役割判定）"],
        ["DesignExamples.md", "Entity / VO / UseCase 等の具体的コード例", "実際の書き方の雛形を確認したいとき"],
    ],
    col_ratios=[0.28, 0.36, 0.36],
    note=("通読不要・ピンポイント参照", "3 ファイルとも正本は PD（Notion）。迷ったタイミングに合わせて必要な 1 冊だけ開く"),
)

# 7. 13-5_notion_pd_tree.png
deck.table_slide(
    "13-5_notion_pd_tree.png",
    "Notion PD の 3 ツリー構造と仕様キャッシュ検索",
    ["ツリー / 領域", "役割・検索手順"],
    [
        ["1. プロジェクトマネジメント", "タスク進捗・議事録・運用管理"],
        ["2. プロダクトドキュメント", "ゲーム仕様の正本（適用範囲：体験版 / 製品版を確認）"],
        ["3. ナレッジベース", "コード規定・技術設計・各職種研修資料の正本"],
        ["高速検索手順", "Docs/NotionSpecifications を rg 検索 → 適用範囲確認 → 末尾リンクから Notion 正本へ"],
        ["参照禁止領域", "Docs/NotionMigration は移行作業台帳のため、現在仕様の根拠に使わない"],
    ],
    col_ratios=[0.30, 0.70],
)

# 8. 13-6_exercise_review.png
deck.bullets_slide(
    "13-6_exercise_review.png",
    "第 13 章演習：規約違反コードレビュー ＆ 仕様検索",
    [
        ("前提ブランチ", "feature/training/<自分の名前>（地続き進行・develop マージ厳禁）"),
        ("演習A：規約違反レビュー", "10 箇所以上の違反を含む ScoreController を指摘し ScoreView へ修正"),
        ("主な違反ポイント", "4.View 名前空間 / static Instance / public set / Find* / Camera.main / 3段アクセス"),
        ("演習B：仕様検索レポート", "Docs/NotionSpecifications を検索し適用範囲・ステータス・実装状況を照合"),
    ],
)

# 9. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：規約とドキュメント運用の 4 原則",
    [
        "① 仕様・規約・設計の唯一の正本は PD（Notion）。リポジトリ内 .md はすべて写し",
        "② CG-xxx の禁止事項（static Instance・public set・Find*・Camera.main 等）と AddComponentMenu 徹底",
        "③ 3 大設計ドキュメントは「構成・役割・雛形」の目的別に迷ったタイミングだけ引く",
        "④ Docs/NotionSpecifications で高速検索し、最終確定は Notion 正本で確認（NotionMigration 禁止）",
    ],
)

deck.credit_slide()
deck.verify_all()
