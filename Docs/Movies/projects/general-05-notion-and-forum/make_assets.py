"""GEN-05 Notion仕様書運用（正本とキャッシュ）＆仕様検討フォーラム 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["teal"]
deck = SlideDeck(OUT, "GEN-05 Notion仕様書運用", accent=ACC, strict=True)

deck.title_slide(
    "title.png",
    "Notion仕様書運用とフォーラム",
    "GEN-05 / 正本とキャッシュ・ライティング規則・仕様検討（約10分）",
    series="全体向け研修",
)
deck.bullets_slide(
    "01_toc.png",
    "本日の 4 トピック",
    [
        "1. Notion 正本と Git キャッシュ（NotionSpecifications）の仕組み",
        "2. ライティング規則と仕様修正時の手順",
        "3. 仕様検討フォーラムの使い方（起票→議論→結論→適用）",
        "4. AI が仕様を読む手順と記録の置き場",
    ],
)
deck.table_slide(
    "02_truth_vs_cache.png",
    "正本とキャッシュの全体マップ",
    ["区分", "場所", "役割"],
    [
        ["正本", "Notion（3ツリー）", "仕様概要 / システム概要 / ワークフロー"],
        ["全体の写し", "Docs/NotionSpecifications/", "非公開リポをサブモジュール化（読取専用）"],
        ["ツール用", "Library/NotionCache/", "git 外キャッシュ（予定）"],
        ["対応表", "notion-cache-map.json", "SinfoniaOperator 管理（予定）"],
    ],
    col_ratios=[0.20, 0.38, 0.42],
    note=("大原則", "正本は常に Notion。ローカルの .md は同期された読み取り専用の写し"),
)
deck.bullets_slide(
    "03_sync_mechanism.png",
    "自動同期の仕組みと禁止事項",
    [
        ("CI 自動同期（3 時間ごと）", "GitHub Actions が差分同期（反映まで最大約 3 時間）"),
        ("手元自動 pull", "Unity 起動時・Claude Code 開始時にサブモジュールを自動更新"),
        ("絶対 NG：全体エクスポート実行", "各自 PC で NotionMarkdownExporter.exe を全体実行しない"),
        ("理由", "1,800 ページ超・約 2,000 リクエストで API レート制限に抵触"),
    ],
)
deck.compare_slide(
    "04_manual_pull_write.png",
    "手動で最新原文を取得・編集する方法",
    {
        "title": "取得・書き込みコマンド",
        "color": ACC,
        "bg": (235, 245, 248),
        "lines": [
            "NotionMarkdownWriter.exe pull \"<ページ>\"",
            ".md パス / URL / ページ ID で指定可",
            "送信は dry-run 確認後に --confirm",
            "秘密トークンは git 外・貼付厳禁",
        ],
    },
    {
        "title": "書き込み許可 5 領域",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "仕様概要 / システム概要",
            "システムリスト / ワークフロー",
            "アセットステータスリスト",
            "上記以外は Notion 画面で直接編集",
        ],
    },
)
deck.table_slide(
    "05_writing_basics.png",
    "ライティング規則① 基本・構成（W-01〜W-12）",
    ["ID", "規則・内容"],
    [
        ["W-01 / 02", "である調 ＋ 句点あり（リスト・括弧内を除く）"],
        ["W-03 / 04", "段落内改行は Shift+Enter ／ H1 は背景グレー"],
        ["W-05", "参考画像はトグル 1 つに 1 枚「作品名：概要説明」"],
        ["W-08 / 09", "1 ページ 1 主題 ／ 仕様概要→詳細説明→仕様意図"],
        ["W-11", "体験版（TGS 2026）向け設定は適用範囲を明記"],
    ],
    col_ratios=[0.20, 0.80],
)
deck.compare_slide(
    "06_writing_ok_ng.png",
    "ライティング規則② AI・検索で壊れない書き方",
    {
        "title": "NG（W-13〜W-21 違反）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "同期ブロック・カラム・画像のみの本文",
            "トグル内に重要規則を隠す",
            "秘密情報の貼り付け",
            "メンションだけで重要情報を省略",
        ],
    },
    {
        "title": "OK：構造化して明記",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "許可ブロックで本文をしっかり記述",
            "ID（CG-012 等）は表 1 列目か見出し先頭",
            "数値 3 つ以上は表（名前/値/単位/正本）",
            "マスターデータは現在値＋アセットパス",
        ],
    },
)
deck.bullets_slide(
    "07_spec_update_flow.png",
    "仕様修正時の 4 つの鉄則（W-22〜W-25）",
    [
        ("W-24：キャッシュ直接編集禁止", "Docs/NotionSpecifications/ を直接編集しても同期で消える"),
        ("W-22：実装 PR と同時に更新", "仕様変更を伴う実装は Notion 正本も同時に更新する"),
        ("W-23：削除・統合前の確認", "ページ削除・統合前に notion-cache-map.json を確認"),
        ("W-25：結論は Notion へ", "Docs/agent/ に結論を残さず Notion 正本へ書き戻す"),
    ],
)
deck.table_slide(
    "08_forum_lifecycle.png",
    "仕様検討フォーラムのステータス遷移",
    ["段階", "ステータス・作業内容"],
    [
        ["1〜2", "新規作成（作成中） → ログに提案内容を記述"],
        ["3〜4", "「検討中」へ変更 → リード・ディレクター確認"],
        ["5（分岐）", "作成中へ差し戻し ／ 却下 ／ 採用"],
        ["6〜7", "「結論」欄に決定事項を記述 → Notion 仕様書へ適用"],
        ["8（完了）", "ステータスを「適用済」へ変更して完了"],
    ],
    col_ratios=[0.20, 0.80],
)
deck.compare_slide(
    "09_forum_example.png",
    "フォーラム起票の OK / NG 比較",
    {
        "title": "NG：曖昧＆放置",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "「判定を緩くしたい」と 1 行だけ記述",
            "ステータスの「作成中」のまま放置",
            "採用後も仕様書に反映しない",
        ],
    },
    {
        "title": "OK：根拠あり＆完走",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "課題・提案・影響範囲・比較案を記述",
            "「検討中」にして査定依頼",
            "採用後に結論記述→反映→「適用済」",
        ],
    },
)
deck.bullets_slide(
    "10_ai_read_steps.png",
    "AI が仕様を読む 5 ステップ",
    [
        ("① 必要ページを絞る", "数件〜十数件の対象ページに絞り込む"),
        ("②〜③ 更新日時を比較", "Notion 側の最終更新日時と手元キャッシュを比較"),
        ("④ 差分だけ再取得", "変更あり・未キャッシュのみ本文を再取得する"),
        ("⑤ 取得不可時は明記", "手元キャッシュで続行し取得日時・未確認を報告"),
    ],
    footer="報告時は「読んだページ ＋ 取得日時」を明記",
)
deck.table_slide(
    "11_where_to_record.png",
    "記録の置き場早見表",
    ["内容", "置き場"],
    [
        ["決定した仕様", "Notion 正本（3 ツリー）"],
        ["仕様の検討・合意形成", "仕様検討フォーラム"],
        ["AI の作業記録・調査メモ", "Docs/agent/（秘密情報禁止・仕様ではない）"],
        ["不具合ログ", "GitHub Issue（現象・再現・原因・対処・防止）"],
    ],
    col_ratios=[0.36, 0.64],
)
deck.compare_slide(
    "12_quiz_exercise.png",
    "理解度チェック（演習 3 問）",
    {
        "title": "問題（Q1〜Q3）",
        "color": ACC,
        "bg": (235, 245, 248),
        "lines": [
            "Q1：NotionSpecifications の誤字を直して PR。OK？",
            "Q2：フォーラムで「採用」になった。次は？",
            "Q3：仕様の結論を Docs/agent/ に書けば終わり？",
        ],
    },
    {
        "title": "解答（A1〜A3）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "A1：NG（W-24：Notion 正本を修正）",
            "A2：結論欄→仕様書適用→「適用済」",
            "A3：NG（W-25：Notion 正本へ反映）",
        ],
    },
)
deck.bullets_slide(
    "13_summary.png",
    "まとめ：今日から守る 4 原則",
    [
        "1. 仕様の正本は Notion、ローカルは読み取り専用キャッシュ",
        "2. ライティング規則（である調・ID 先頭・禁止ブロック回避）",
        "3. 仕様変更はフォーラムで「検討中→採用→結論→適用済」",
        "4. AI 記録は Docs/agent/、不具合は Issue、決定仕様は Notion",
    ],
)
deck.credit_slide("credit.png")
deck.verify_all()
