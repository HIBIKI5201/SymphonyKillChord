"""動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "..", "tools")))

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "第10章 規約とドキュメント", accent=ACC, strict=True)

deck.title_slide("title.png", "第10章 規約とプロジェクト ドキュメント", "番号で引いて、正本で確かめる")

deck.table_slide(
    "naming.png",
    "命名の規約",
    ["対象", "書き方", "例", "規約"],
    [
        ["フィールド", "_ ＋キャメルケース", "_comboText", "CG-030"],
        ["クラス・メソッド", "パスカルケース", "ComboHudPresenter", "CG-031"],
        ["引数", "キャメルケース", "comboCount", "CG-032"],
        ["定数", "アッパースネークケース", "MAX_WAIT_FRAME", "CG-033"],
        ["イベント / ハンドラ", "On… / Handle…", "OnPauseChanged", "CG-034・035"],
        ["interface", "I で始める", "IComboHudViewModel", "CG-036"],
        ["bool のプロパティ", "Is / Has で始める", "IsFinished", "CG-038"],
    ],
    col_ratios=[0.22, 0.27, 0.31, 0.2],
)

deck.bullets_slide(
    "writing.png",
    "書き方の規約",
    [
        ("<summary> を日本語で付ける", "すべてのメソッド・公開プロパティ・クラスに。文末は「。」（CG-020〜028）"),
        ("省略しない", "アクセス修飾子（CG-052）、1行のブロックでも波カッコ（CG-054）"),
        ("1ファイルに公開型は1つ", "ファイル名は型名と同じ（CG-055）。マジックナンバーは定数に（CG-053）"),
        ("エラーログの形", "[{nameof(ClassName)}] メッセージ、MonoBehaviour なら第2引数に this（CG-080）"),
    ],
)

deck.bullets_slide(
    "design_rules.png",
    "設計に関わる規約",
    [
        ("静的シングルトンを作らない", "CG-058"),
        ("Composition はつなぐことに専念する", "CG-059"),
        ("View でシーンを探し回らない", "SerializeField か Composition から渡す（CG-071）"),
        ("Camera.main を直接使わない", "CG-072"),
        ("大きくなったら分割を考える", "1ファイル400行・1メソッド60行（CG-060）、3段以上たどらない（CG-061）"),
    ],
)

deck.table_slide(
    "project_docs.png",
    "プロジェクト ドキュメントの探し方",
    ["探したいもの", "見る場所"],
    [
        ["ゲームの概要・コンセプト", "基本情報"],
        ["機能ごとの仕様", "システム > 仕様概要、システム概要"],
        ["言葉の意味", "システム > 用語"],
        ["実装済みか、誰が担当か", "マネジメント > ステータスリスト の実装リスト"],
        ["チームの進め方・手引き", "マネジメント > ワークフロー"],
    ],
    col_ratios=[0.4, 0.6],
    note=("仕様とコードが食い違っていたら", "勝手にどちらかに合わせず、チャンネルで確認する"),
)

deck.bullets_slide(
    "repo_mirror.png",
    "リポジトリから仕様を読む",
    [
        ("仕様書リポジトリ", "Notion のプロジェクト ドキュメントを3時間ごとに写している"),
        ("本体では Docs/NotionSpecifications", "サブモジュールとして入っている"),
        ("検索や AI から探せる", "エディタの検索や AI エージェントで仕様を引ける"),
    ],
)

deck.compare_slide(
    "summary.png",
    "まとめ と 演習",
    {"title": "この章のまとめ", "color": ACC, "bg": (235, 242, 252), "lines": [
        "規約の正本は CodeGuidelines.md",
        "レビューでは CG 番号で指摘される",
        "仕様の正本は Notion のプロジェクト ドキュメント",
        "実装状況は実装リストで見る",
    ]},
    {"title": "演習", "color": COLORS["PU"], "bg": (253, 240, 232), "lines": [
        "第1〜4章の演習のコードを規約と照らし合わせ、違反を3つ以上直す",
        "第6〜8章の言葉を1つ選び、用語ページで引いて一言でまとめる",
    ]},
)

deck.credit_slide()
deck.verify_all()
