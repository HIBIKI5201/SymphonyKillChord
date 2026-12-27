"""GEN-07 社内ツール実践ガイド（Debugger・Ticket・SinfoniaOperator）動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["purple"]
deck = SlideDeck(OUT, "GEN-07 社内ツール実践", accent=ACC, strict=True)

deck.title_slide(
    "title.png",
    "社内ツール実践ガイド",
    "GEN-07 / Debugger・Ticket・SinfoniaOperator（約12分）",
    series="全体向け研修",
)
deck.bullets_slide(
    "01_toc.png",
    "本日の 4 トピック",
    [
        "1. KillChordDebugger による実行中状態確認",
        "2. TicketSystem によるマスターシーンロック運用",
        "3. Inspector / Project 拡張と SourceDataProvider 概要",
        "4. SinfoniaOperator と役職別ツール早見表",
    ],
)
deck.bullets_slide(
    "02_debugger_overview.png",
    "KillChordDebugger とは？",
    [
        ("起動メニュー", "Window / KillChord / KillChordDebugger（全員対象）"),
        ("SaveData タブ", "現在のセーブデータの中身を閲覧・検証"),
        ("LogicGraph タブ", "実行中ロジックの状態遷移を視覚的に追跡"),
        ("関連機能", "SkillBuildDebugger（装備構成確認） / AI 向け AIDebugPlay"),
    ],
)
deck.compare_slide(
    "03_debugger_usecases.png",
    "デバッグ効率の OK / NG 比較",
    {
        "title": "NG：毎回 Debug.Log を仕込む",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "ログ追加 → 再コンパイル → 最初からプレイ",
            "調査に時間がかかる",
            "ログの消し忘れが発生する",
        ],
    },
    {
        "title": "OK：Debugger でリアルタイム確認",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "PlayMode 中に SaveData / LogicGraph を確認",
            "コードを触らず原因を切り分け",
            "不具合報告時の状態添付にも活用可",
        ],
    },
)
deck.bullets_slide(
    "04_ticket_setup.png",
    "TicketSystem 初期設定",
    [
        ("目的", "Unity シーンの同時編集コンフリクトを防ぐロック管理（GAS 連携）"),
        ("設定場所", "Project Settings > KillChord > TicketSystem > Editor"),
        ("入力項目", "gasURL / apiKey / userName の 3 項目を入力"),
        ("保存先と秘密", "UserSettings/KillChord/（git 外）。URL/Key は公開貼付厳禁"),
    ],
)
deck.table_slide(
    "05_ticket_colors.png",
    "TicketSystem の色と操作手順",
    ["表示色", "状態", "操作ルール"],
    [
        ["赤", "他メンバーが作業中", "編集禁止！"],
        ["緑", "空き状態", "「使用する」ボタンで取得して作業開始"],
        ["青", "自分が作業中", "作業終了・push 後に必ず「解放する」"],
    ],
    col_ratios=[0.16, 0.34, 0.50],
    note=("新規追加", "Project Settings > TicketSystem > Management でチケット発行"),
)
deck.compare_slide(
    "06_ticket_warnings.png",
    "TicketSystem の絶対注意点",
    {
        "title": "NG：事故につながる操作",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "作業後に「解放する」を押し忘れる",
            "警告を無視して他人のシーンを保存",
            "「チケットの破棄」を気軽に押す",
        ],
    },
    {
        "title": "OK：安全な運用",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "作業終了 ＝ 即「解放する」を徹底",
            "誤保存時は SourceTree で変更を破棄",
            "ネット接続状態で利用する",
        ],
    },
)
deck.table_slide(
    "07_inspector_project_ext.png",
    "Inspector ＆ Project ウィンドウ拡張",
    ["拡張機能", "表示内容"],
    [
        ["Inspector プレビュー", "キャラレーダーグラフ・Wave マップ・ステージツリー"],
        ["Project 青バッジ", "Addressables に登録済み"],
        ["Project 橙バッジ", "Source Data Provider の Collection 登録済み"],
        ["Project 緑バッジ", "BuildDependency（複数該当時は両方表示）"],
    ],
    col_ratios=[0.32, 0.68],
)
deck.compare_slide(
    "08_source_data_provider.png",
    "SourceDataProvider と Variant / Build Profile",
    {
        "title": "NG：よくある勘違い",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "プランナーが Rebuild All DataID Hashes を押す",
            "Variant 切替だけで体験版ビルドになると思う",
        ],
    },
    {
        "title": "OK：正しい使い分け",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "Rebuild はハッシュずれ時に PG が実行",
            "ビルド収録はツールバー KillChord/Build Profile",
        ],
    },
)
deck.table_slide(
    "09_sinfonia_operator_suite.png",
    "SinfoniaOperator 全体像（4 ツール）",
    ["ツール名", "主な役割"],
    [
        ["SinfoniaOperator 本体", "毎朝 7 時通知 ＋ 常駐 Bot（/spec・/branches）"],
        ["NotionMarkdownExporter", "3 時間ごと CI 自動同期（手元全体実行禁止）"],
        ["NotionMarkdownWriter", "許可 5 領域へ pull / push（--confirm 送信）"],
        ["DiscordLogExporter", "Discord ログを Docs/DiscordLog/ へ出力"],
    ],
    col_ratios=[0.34, 0.66],
)
deck.table_slide(
    "10_role_tool_matrix_1.png",
    "役職別ツール早見表①（全員・企画・シナリオ・UI）",
    ["役職", "主なツール"],
    [
        ["全員", "KillChordDebugger / SpecViewer / Discord /spec"],
        ["プランナー", "PlannerMasterDataWindow / Import CSV"],
        ["シナリオ", "Import CSV / DriveImportSync (Sync Now)"],
        ["UI・PG", "Tools / Build / Validate Fonts（ビルド前自動）"],
    ],
    col_ratios=[0.24, 0.76],
)
deck.table_slide(
    "11_role_tool_matrix_2.png",
    "役職別ツール早見表②（プログラマー向け）",
    ["カテゴリ", "メニュー / ツール"],
    [
        ["ロック・管理", "Window / KillChord / TicketSystem・SinfoniaOperator"],
        ["ビルド", "Tools / AutoBuilder ／ メインツールバー Build Profile"],
        ["Addressables", "Tools / Addressables / Validate Keys 他"],
        ["データ・翻訳", "Rebuild All DataID Hashes ／ Localization セットアップ"],
    ],
    col_ratios=[0.26, 0.74],
)
deck.compare_slide(
    "12_quiz_exercise.png",
    "理解度チェック（演習 3 問）",
    {
        "title": "問題（Q1〜Q3）",
        "color": ACC,
        "bg": (244, 240, 252),
        "lines": [
            "Q1：赤色シーンを誤保存しようとして警告が出たら？",
            "Q2：プランナーが毎回 Hash 再構築を押す？",
            "Q3：Discord で仕様書を検索するコマンドは？",
        ],
    },
    {
        "title": "解答（A1〜A3）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "A1：キャンセル（保存済みなら破棄）",
            "A2：NG（PG がずれ修復時に実行）",
            "A3：/spec query:<質問文>",
        ],
    },
)
deck.bullets_slide(
    "13_summary.png",
    "まとめ：今日から活かす 4 ステップ",
    [
        "1. PlayMode 調査はまず KillChordDebugger を開く",
        "2. シーン編集は TicketSystem で「取得→作業→即解放」",
        "3. Inspector プレビューと Project バッジで登録状態を確認",
        "4. 自分の役職ツールと Discord /spec を活用する",
    ],
)
deck.credit_slide("credit.png")
deck.verify_all()
