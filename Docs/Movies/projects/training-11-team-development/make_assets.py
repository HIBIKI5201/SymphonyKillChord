"""動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "..", "tools")))

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "第11章 チーム開発の流れ", accent=ACC, strict=True)

deck.title_slide("title.png", "第11章 チーム開発の流れ", "ブランチ・PR・AI エージェント")

deck.code_slide(
    "branch.png",
    "ブランチの名前",
    [
        "feature/[段階]/[作業名]/[自分の名前]",
        "",
        "// 例",
        "feature/demo/just-judgement/hibiki",
        "",
        "// 空のまま push すると自動で作られる",
        "feature/demo/just-judgement/master",
    ],
    notes=[
        ("develop が本流", "develop や master に直接コミットしない", COLORS["NG"]),
        ("段階は作業の対象で選ぶ", "demo・release・tools など"),
        ("作ったら、まず空で push", "GitHub Actions が同じ階層に master を作る"),
    ],
)

deck.bullets_slide(
    "pr_flow.png",
    "PR の流れ",
    [
        ("自分のブランチで作業する", "コミットして push する"),
        ("同じ階層の master へ PR", "自分でマージする"),
        ("master → develop の Draft PR", "自動で作られる"),
        ("レビューを受けて develop へ", "feature/ 以外のブランチは develop へ直接 PR"),
    ],
)

deck.table_slide(
    "pr_template.png",
    "PR テンプレートに書くこと",
    ["節", "書くこと"],
    [
        ["必須チェック", "コンパイルエラーが無い、関係するシーンで Play を1回通した"],
        ["概要", "何を実現したかを1〜2文で"],
        ["クローズする Issue", "#番号 を1行ずつ"],
        ["原因", "不具合なら、何と何がずれていたか"],
        ["対処", "変えたクラス・メソッドと、どう実現したか"],
        ["仕様への影響", "Notion の変更を伴うか。伴うならページ名"],
    ],
    col_ratios=[0.25, 0.75],
    note=("確認していないことを「確認済み」と書かない", "目標: レビュアーが PR 文だけで判断できること"),
)

deck.bullets_slide(
    "ai_agent.png",
    "AI エージェントとの協業",
    [
        ("AI も実装・修正・PR を行う", "PR のレビューは人が行う"),
        ("決まりは AGENTS.md", "Claude は CLAUDE.md から読む"),
        ("「feature-flow で進めて」と頼む", "ブランチ名の自分の名前の位置が agent になる"),
        ("レビューの見どころ", "レイヤーの向き・Composition のロジック・「確認済み」が本当か"),
    ],
)

deck.compare_slide(
    "summary.png",
    "まとめ と 演習",
    {"title": "この章のまとめ", "color": ACC, "bg": (253, 240, 232), "lines": [
        "feature/[段階]/[作業名]/[名前]",
        "作業ブランチ → 同じ階層の master",
        "master → develop の Draft は自動",
        "PR 文だけで判断できるように書く",
        "AI の PR も人がレビューする",
    ]},
    {"title": "演習: ブランチ名と PR 先", "color": COLORS["MB"], "bg": (235, 242, 252), "lines": [
        "デモ版の「ポーズ画面」を作るとき",
        "README の誤字を直すとき",
    ]},
)

deck.credit_slide()
deck.verify_all()
