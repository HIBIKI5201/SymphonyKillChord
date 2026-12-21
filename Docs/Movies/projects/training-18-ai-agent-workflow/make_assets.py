"""PRG-18 プログラマー実践⑥ AIエージェント協業とUnity Loop MCP活用 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["purple"]
deck = SlideDeck(OUT, "実践⑥ AI協業・uloop", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "AI エージェント協業と uloop 活用",
    "PRG-18 / CG-002・Notionキャッシュ・skc-*スキル・説明責任",
    series="プログラマー実践⑥",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. AI エージェント作業環境と agent ブランチ運用規定",
        "2. NotionSpecifications キャッシュの仕様読込手順",
        "3. Unity Loop MCP（uloop）と skc-* スキル活用",
        "4. AI 生成コードの説明責任とセルフレビュー観点",
    ],
)

# 3. 18-1_cg002_policy.png
deck.bullets_slide(
    "18-1_cg002_policy.png",
    "SKC の AI 協業基本ルール（CG-002）",
    [
        ("① AI は開発パートナー、最終承認は人間", "実装・PR 作成は OK だがレビューとマージ承認は人間が担う"),
        ("② スコープ外を勝手に変更しない", "依頼者の明示的な指示がないファイルは触らない"),
        ("③ 全正本は PD（Notion）、.md は写し", "AGENTS.md / CodeGuidelines / 設計書 / AgentUsage.md を前提読込"),
    ],
)

# 4. 18-2_agent_branch.png
deck.compare_slide(
    "18-2_agent_branch.png",
    "agent ブランチ運用規定（OK / NG 比較）",
    {
        "title": "OK：分離・小規模 PR",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "agent/<task-name> 等で人間作業と分離",
            "1 タスク 1 小規模 PR でレビュー容易化",
            "差分を最小限に保ち根拠を明記",
        ],
    },
    {
        "title": "NG：直 push・混在 PR",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "develop への直接 push",
            "無関係なフォーマット修正やリファクタ混入",
            "コンパイル・動作未確認で PR 提出",
        ],
    },
)

# 5. 18-3_notion_specs_cache.png
deck.table_slide(
    "18-3_notion_specs_cache.png",
    "PD 正本原則とローカル .md キャッシュの仕組み",
    ["要素", "役割・同期タイミング"],
    [
        ["PD（Notion）", "仕様・規約・設計書すべてにおける唯一の正本"],
        ["リポジトリ .md", "CodeGuidelines 等を含むローカルの同期写し"],
        ["CI 自動同期", "Docs/NotionSpecifications サブモジュールを3時間毎更新"],
        ["起動時自動 pull", "NotionSpecificationsAutoPull.cs が Editor 起動時に実行"],
    ],
    col_ratios=[0.28, 0.72],
    note=("差異時の原則", "ローカルの写しと PD（Notion）が食い違う場合は、常に PD（Notion）を正とする"),
)

# 6. 18-4_spec_reading_flow.png
deck.bullets_slide(
    "18-4_spec_reading_flow.png",
    "仕様ズレを防ぐ AI プロンプト 4 ステップ",
    [
        ("① 対象仕様書パスを明示", "Docs/NotionSpecifications/*.md を最初に読ませる"),
        ("② レイヤーと参考クラスを指示", "配置先と既存お手本（例: BattleDamageCalculator）を指定"),
        ("③ 設計合意を先に取る", "「変更前に設計案と対象ファイル一覧を提示して」と頼む"),
        ("④ 実装後に差分と根拠を報告", "意図せぬ変更や推測実装をその場で検出する"),
    ],
)

# 7. 18-5_uloop_mcp.png
deck.table_slide(
    "18-5_uloop_mcp.png",
    "Unity Loop MCP（uloop）でできること",
    ["機能", "効果"],
    [
        ["コンパイル結果取得", "CS エラー・警告を AI が即座に検知・修正"],
        ["Console ログ確認", "実行時エラーや例外を直接解析"],
        ["uloop-run-tests", "KillChord.Tests.EditMode を自律実行し回帰検証"],
        ["シーン・アセット確認", "生成→コンパイル→テストのループを高速化"],
    ],
    col_ratios=[0.30, 0.70],
)

# 8. 18-6_skc_skills.png
deck.table_slide(
    "18-6_skc_skills.png",
    "プロジェクトスキル（skc-*）の活用例",
    ["スキル名", "用途"],
    [
        ["skc-architecture-audit", "層境界・循環依存・設計規約の監査"],
        ["skc-notion-spec-write", "Notion 仕様書の規約準拠 pull / dry-run / push"],
        ["skc-training-movie", "研修動画スライド・台本生成と検証"],
    ],
    col_ratios=[0.34, 0.66],
    note=("メリット", "長いプロンプトを毎回書かずに、チーム共通の品質基準を再現性高く呼べる"),
)

# 9. 18-7_accountability.png
deck.compare_slide(
    "18-7_accountability.png",
    "AI 生成コードの説明責任（OK / NG 姿勢）",
    {
        "title": "NG：丸投げ姿勢",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "「AI が書いたので分かりません」",
            "「とりあえず動いたので PR 出しました」",
            "責任を AI に押し付ける姿勢",
        ],
    },
    {
        "title": "OK：理解して責任を持つ",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "AI の全面活用は大歓迎",
            "全行の設計意図・層配置・副作用を説明可能",
            "PR を出した人間がコードの責任者",
        ],
    },
)

# 10. 18-8_self_review_checklist.png
deck.bullets_slide(
    "18-8_self_review_checklist.png",
    "PR 前セルフレビュー 5 大チェック観点",
    [
        ("① 境界・循環依存", "レイヤー違反や循環参照が発生していないか"),
        ("② 禁止 API 混入", "Camera.main / Find* / EventBus / Forget() / 旧属性なし"),
        ("③ 破棄・例外規約", "Dispose・購読解除・SKC0016 が守られているか"),
        ("④ テスト・差分衛生", "EditMode テスト全緑＆スコープ外変更なし"),
    ],
)

# 11. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：AI と最高の開発速度を出す 4 つの習慣",
    [
        "1. CG-002 と agent ブランチ分離・小規模 PR を徹底",
        "2. 正本は PD（Notion）、.md は写し。実装前に読ませて設計合意",
        "3. uloop と skc-* スキルでコンパイル・テスト検証まで自動化",
        "4. 全行の説明責任を持ち、5 大観点でセルフレビュー",
    ],
)

# 12. credit.png
deck.credit_slide("credit.png")
deck.verify_all()
