"""GEN-06 SourceTree実践＆トラブルシューティング 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "GEN-06 SourceTree実践", accent=ACC, strict=True)

deck.title_slide(
    "title.png",
    "SourceTree実践＆トラブル対処",
    "GEN-06 / master pull・.meta 事故防止・コンフリクト初動（約10分）",
    series="全体向け研修",
)
deck.bullets_slide(
    "01_toc.png",
    "本日の 4 トピック",
    [
        "1. 作業前後の master pull と安全なブランチ切替",
        "2. Unity の .meta 事故・不要変更の戻し方",
        "3. コンフリクト発生時の初動（画面を閉じずに報告）",
        "4. サブモジュール同期トラブル対処",
    ],
)
deck.table_slide(
    "02_branch_structure.png",
    "ブランチ構成と命名規定",
    ["ブランチ", "役割・命名ルール"],
    [
        ["main", "安定版（Vertical Slice）"],
        ["develop", "最新統合ブランチ"],
        ["feature/[段階]/[名前]/[個人]", "段階: demo/beta/release/research"],
        ["デザイナー / AI", "個人名に designer / agent を使用"],
        ["hotfix/<Issue番号>", "緊急修正（TGS期は hotfix/tgs-<番号>）"],
    ],
    col_ratios=[0.36, 0.64],
    note=("自動生成", "個人ブランチ作成・空 push で同階層 master が自動生成される"),
)
deck.bullets_slide(
    "03_eight_steps.png",
    "毎日の作業 8 ステップ",
    [
        ("①〜② 作業前同期", "同階層 master からプル → 更新があれば自分ブランチへ push"),
        ("③〜⑤ コミット前同期", "担当作業 → 再び master からプル → 更新があれば push"),
        ("⑥〜⑦ コミット・反映", "対象ファイル＋.meta をコミット → 自分ブランチへ push"),
        ("⑧ PR 作成・マージ", "個人→master セルフマージ → develop 向け Draft PR 自動生成"),
    ],
)
deck.compare_slide(
    "04_safe_branch_switch.png",
    "安全なブランチ切替（OK / NG）",
    {
        "title": "NG：未コミット変更のまま切替",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "変更が残ったまま別ブランチをダブルクリック",
            "別ブランチへ差分が混入する",
            "チェックアウトエラーや消失の原因に",
        ],
    },
    {
        "title": "OK：空の状態を確認してから切替",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "ファイルステータスが空か確認",
            "途中ならコミットまたはスタッシュ",
            "不要な差分なら「破棄」してから切替",
        ],
    },
)
deck.compare_slide(
    "05_meta_accident.png",
    "Unity の .meta 事故とは？",
    {
        "title": "NG：本体だけコミット",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "画像や Prefab だけステージ",
            ".meta の GUID が共有されない",
            "他メンバー環境で Missing 参照切れ！",
        ],
    },
    {
        "title": "OK：常にペアで操作",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "アセット本体と .meta を必ずペア選択",
            "削除時も .meta ごと削除してコミット",
            "黄鉛筆=変更 / 青?=新規 / 赤-=削除",
        ],
    },
)
deck.bullets_slide(
    "06_discard_changes.png",
    "不要変更の安全な戻し方",
    [
        ("① 変更した覚えがないファイルを選択", "触っていないシーン・アセットの差分を確認"),
        ("② 右クリック → 「破棄（Discard）」", "青? の新規不要ファイルは「削除」で戻す"),
        ("③ 誤保存シーンも即座に破棄", "他人がロック中のシーンを触ったらコミットせず破棄"),
        ("注意：「すべて破棄」は厳重注意", "自分の必要な作業まで消えるため個別選択を徹底"),
    ],
)
deck.compare_slide(
    "07_conflict_first_aid.png",
    "コンフリクト発生時の初動（絶対ルール）",
    {
        "title": "NG：パニック行動",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "エラー画面をすぐ閉じてしまう",
            "焦って強制プッシュする",
            "勘でどちらか一方を上書きする",
        ],
    },
    {
        "title": "OK：閉じずに記録・報告",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "① 表示されたエラー画面を閉じない",
            "② スクリーンショットを撮る",
            "③ エラー内容＋操作内容をリードへ連絡",
        ],
    },
)
deck.bullets_slide(
    "08_conflict_report_template.png",
    "リードへ送るトラブル報告テンプレート",
    [
        ("① 発生ブランチ", "例：feature/demo/battle/yamada"),
        ("② 自分が行った操作", "例：コミット前に同階層 master からプルした"),
        ("③ エラーメッセージ全文", "スクリーンショットも必ず添付する"),
        ("④ 触っていたファイル名", "該当アセットやシーン名を箇条書きで共有"),
    ],
)
deck.table_slide(
    "09_submodule_overview.png",
    "SKC の 2 大サブモジュールと初期セットアップ",
    ["項目", "内容"],
    [
        ["クローン先パス", "日本語・空白を含まない（SymphonyKillChord）"],
        ["初回実行", "Setup.bat（Win） / Setup.command（Mac）"],
        ["サブモジュール①", "AssetStoreTools（外部・有料アセット関連）"],
        ["サブモジュール②", "Docs/NotionSpecifications（非公開仕様書）"],
    ],
    col_ratios=[0.28, 0.72],
)
deck.table_slide(
    "10_submodule_trouble.png",
    "サブモジュール同期トラブル 3 選と対処法",
    ["症状", "対処法"],
    [
        ["フォルダが空・コンパイルエラー", "Setup.bat / Setup.command を再実行"],
        ["非公開リポの認証エラー", "GitHub アクセス権と認証確認→リードへ連絡"],
        ["未ステージにポインタ変更", "意図しない更新ならステージせず破棄・同期"],
    ],
    col_ratios=[0.42, 0.58],
)
deck.bullets_slide(
    "11_pr_checklist.png",
    "PR 作成とマージ前の最終チェック",
    [
        ("① 個人 → 同階層 master", "セルフマージ OK（CI の pr-target 通過確認）"),
        ("② master → develop", "自動で Draft PR が生成される"),
        ("③ 必須チェック 1", "コンパイルエラーが無いことを確認した"),
        ("④ 必須チェック 2", "変更が関係しうるシーンで PlayMode を 1 回以上通過"),
    ],
)
deck.compare_slide(
    "12_quiz_exercise.png",
    "理解度チェック（演習 3 問）",
    {
        "title": "問題（Q1〜Q3）",
        "color": ACC,
        "bg": (253, 240, 232),
        "lines": [
            "Q1：.meta をステージし忘れると何が起きる？",
            "Q2：コンフリクトが出たら最初にやることは？",
            "Q3：クローン後にサブモジュールが空だったら？",
        ],
    },
    {
        "title": "解答（A1〜A3）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "A1：GUID 不一致で Missing 参照切れ事故",
            "A2：画面を閉じず内容＋操作をリードへ報告",
            "A3：Setup.bat（Mac: Setup.command）実行",
        ],
    },
)
deck.bullets_slide(
    "13_summary.png",
    "まとめ：事故ゼロのための 4 習慣",
    [
        "1. 作業前とコミット前に必ず同階層 master からプル＆プッシュ",
        "2. .meta は常にペアでコミット、不要変更は右クリック「破棄」",
        "3. コンフリクト時は画面を閉じずに「エラー内容＋操作」を報告",
        "4. サブモジュール異常は Setup.bat 再実行と不要ポインタ混入防止",
    ],
)
deck.credit_slide("credit.png")
deck.verify_all()
