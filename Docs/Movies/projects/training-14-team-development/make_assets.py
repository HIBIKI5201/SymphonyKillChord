"""PRG-14 第14章 チーム開発の流れ 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["green"]
deck = SlideDeck(OUT, "第14章 チーム開発の流れ", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "第14章 チーム開発の流れ",
    "PRG-14 / ブランチ命名規則・編集前の空 push・PR テンプレート・AI 協業",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. SKC ブランチ命名規則と保護ルール",
        "2. 編集前の「空 push」が必須な理由と Git 衛生 3 大禁止事項",
        "3. 2 つの PR ルートと PR テンプレートの鉄則",
        "4. AI エージェント協業ルールと人間レビュアーの 4 大観点",
    ],
)

# 3. 14-1_branch_naming.png
deck.table_slide(
    "14-1_branch_naming.png",
    "ブランチ命名規則の完全一覧",
    ["ブランチパターン", "役割・PR 先", "注意点"],
    [
        ["main / develop", "安定版 / 統合用メイン", "直接コミット・直接 push 厳禁"],
        ["feature/[段階]/[作業名]/[ロール]", "通常の機能開発作業ブランチ", "末尾に個人名/designer/agent（先頭agent/不可）"],
        ["feature/[段階]/[作業名]/master", "機能単位の自動統合用ブランチ", "初回 push 自動生成（手動作成・直コミット禁止）"],
        ["hotfix/[Issue番号]", "緊急バグ修正ブランチ", "直接 develop へ PR を作成"],
        ["feature/training/<自分の名前>", "プログラマー研修専用ブランチ", "第16章まで地続き進行・develop マージ厳禁"],
    ],
    col_ratios=[0.35, 0.25, 0.40],
)

# 4. 14-2_empty_push_flow.png
deck.compare_slide(
    "14-2_empty_push_flow.png",
    "なぜ「編集前の空 push」が必須なのか（OK / NG）",
    {
        "title": "OK：1 文字も編集する前に空 push",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "develop 最新化 → 作業ブランチ作成 → 即空 push",
            "AutoCreateMasterBranch.yml がまっさらな master 生成",
            "以降に作業コミット → master へ PR ＆ セルフマージ",
            "AutoCreateDevelopPullRequest が Draft PR を自動起票",
        ],
    },
    {
        "title": "NG：編集コミット後の初回 push",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "作業枝と自動生成 master が同じコミットになってしまう",
            "差分ゼロ判定で作業枝 → master の PR が作れなくなる",
            "リカバリーは手動 PR か workflow_dispatch 実行",
            "develop 最新化は GitHub 上で develop → master 同期 PR",
        ],
    },
)

# 5. 14-3_git_hygiene.png
deck.bullets_slide(
    "14-3_git_hygiene.png",
    "絶対に守るべき Git 衛生の 3 大禁止事項",
    [
        ("① 保護ブランチへの直接コミット・直接 push 禁止", "main・develop・各同階層 master は必ず PR 経由でのみ更新する"),
        ("② .meta 漏れ・孤立 .meta 放置禁止", ".cs だけ上げると他環境で GUID 再生成 → シーンで Missing Script が発生"),
        ("③ 不要変更・デバッグ残骸の混入禁止", "閲覧保存の Scene/Prefab や一時 Debug.Log を混ぜない"),
        ("④ git add . / git add -A 絶対禁止！", "必ず git status / git diff で 1 ファイルずつ確認してステージングする"),
    ],
)

# 6. 14-4_pr_routes_template.png
deck.table_slide(
    "14-4_pr_routes_template.png",
    "2 つの PR ルートと PR テンプレートの鉄則",
    ["項目", "ルール・記載ポイント"],
    [
        ["ルート A（feature/ 系）", "作業枝 → 同階層 master（セルフマージ）→ Draft PR（自動）→ develop"],
        ["ルート B（hotfix/ 等）", "作業枝 → 直接 develop へ PR を作成してレビュー"],
        ["必須チェック欄", "コード変更なし等で不要時はチェックを付けた上で末尾括弧に理由を明記"],
        ["クローズする Issue", "- #1234 の形式で書くと自動生成される Draft PR に Closes #1234 として引継"],
        ["最大の鉄則", "「未確認のものを確認済みと書かない」確認手法と未確認論点を正直に明記"],
    ],
    col_ratios=[0.28, 0.72],
)

# 7. 14-5_ai_and_review.png
deck.table_slide(
    "14-5_ai_and_review.png",
    "AI 協業ルールと人間レビュアーの 4 大観点",
    ["分類", "運用ルール / レビュー観点"],
    [
        ["AI 指示の一元化", "全規約の正本は PD（Notion）。リポジトリ側は AGENTS.md に集約（CLAUDE.md は参照のみ）"],
        ["CG-002（無断変更禁止）", "調査・レビュー依頼で AI にコード変更させず、明示指示時のみ実装"],
        ["レビュー①② 設計", "レイヤー境界・依存方向違反なし ／ CG-059（Composition 層ロジック排除）"],
        ["レビュー③④ 真偽・衛生", "「確認済み」テストのハルシネーション検証 ／ NonAlloc・.meta の Git 衛生"],
    ],
    col_ratios=[0.28, 0.72],
)

# 8. 14-6_exercise_ch14.png
deck.bullets_slide(
    "14-6_exercise_ch14.png",
    "第 14 章演習：ブランチ判定 ＆ PR テンプレート実践",
    [
        ("前提ブランチ", "feature/training/<自分の名前>（地続き進行・develop マージ厳禁）"),
        ("演習A：6 シナリオ判定", "demo/release/tools/hotfix/研修/develop同期 のブランチ名・コマンド・PR先を判定"),
        ("演習B：PR テンプレート記入", ".github/PULL_REQUEST_TEMPLATE.md 全 8 項目を事実ベースで作成しセルフレビュー"),
        ("完了条件", "「確認済み」と「未確認」を正確に分けた状態でローカルコミット"),
    ],
)

# 9. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：SKC チーム開発の 4 つの鉄則",
    [
        "① ブランチ命名規則を守り、末尾にロールを配置（研修ブランチは develop マージ厳禁）",
        "② 作業ブランチ作成直後の「編集前空 push」で同階層 master を自動生成する",
        "③ .meta 追従（git add -A 禁止）と「未確認を確認済みと書かない」誠実な PR を徹底",
        "④ リポジトリ内 AI 指示は AGENTS.md 一元化（正本は PD）、レビュー 4 大観点を徹底",
    ],
)

deck.credit_slide()
deck.verify_all()
