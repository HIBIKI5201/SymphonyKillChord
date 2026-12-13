"""PRG-00 第0章 はじめに 動画素材（assets/ のスライド画像）を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "第0章 はじめに", accent=ACC, strict=True)

# 1. slide_01_title.png
deck.title_slide(
    "slide_01_title.png",
    "第0章 はじめに",
    "全体ロードマップ・正本ルール・15分ルール・ブランチ作成",
)

# 2. slide_02_roadmap.png
c = deck.new_slide("全17章ロードマップ（第0章〜第16章）", "slide_02_roadmap.png")
blocks = [
    ("基礎編（第0〜7章）", COLORS["MB"], (235, 242, 252), [
        "第0〜3章: 環境・MonoBehaviour・ピュアクラス",
        "第4章: interface / 合成 / DI / Entity",
        "第5章: async / await / Awaitable",
        "第6章: イベント駆動（CG-062）",
        "第7章: パフォーマンスと NonAlloc",
    ]),
    ("設計編（第8〜12章）", COLORS["TEAL"], (235, 246, 250), [
        "第8章: クリーンアーキテクチャと 6 層",
        "第9章: 1機能を全6レイヤー縦貫通",
        "第10章: Composition 層と初期化順序",
        "第11章: データの入口 InfraStructure",
        "第12章: SymphonyFramework 活用",
    ]),
    ("実践編（第13〜16章）", COLORS["PU"], (253, 240, 232), [
        "第13章: 規約と PD ドキュメント読解",
        "第14章: チーム開発の流れと PR",
        "第15章: 総合演習（設計〜実装統合）",
        "第16章: 最終実践課題",
        "  → タワーディフェンス開発（1週間）",
    ]),
]
for idx, (title, col, bg, lines) in enumerate(blocks):
    x = 80 + idx * 600
    c.box((x, 165, x + 540, 675), radius=18, fill=bg, outline=col, width=4)
    c.ctext(x + 270, 195, title, size=34, fill=col)
    cy = 275
    for line in lines:
        used = c.wrapped_text(x + 32, cy, "・" + line, size=24, fill=COLORS["INK"], max_w=476, safe_y=660)
        cy += used + 18
    if idx < 2:
        c.ctext(x + 570, 405, "→", size=44, fill=COLORS["INK"])
c.box((80, 710, 1840, 825), radius=14, fill=COLORS["CARD"], outline=ACC, width=3)
c.ctext(960, 745, "第0章〜第16章まで 1 本の研修ブランチ（Assets/Training/ 配下）で地続き進行", size=32, fill=ACC)
deck.save(c, "slide_02_roadmap.png")

# 3. slide_03_game_overview.png
deck.table_slide(
    "slide_03_game_overview.png",
    "ゲーム概要：Symphony Kill Chord",
    ["項目", "仕様・技術要件"],
    [
        ["タイトル", "Symphony Kill Chord（シンフォニー キル コード）"],
        ["ジャンル", "TPS 3D アクション × リズムゲーム"],
        ["エンジン", "Unity 6"],
        ["プラットフォーム", "Android（メインターゲット）／ Windows（サブターゲット）"],
        ["技術的特徴", "音楽ビート同期・GC スパイク抑制（NonAlloc）・大人数並行開発向けの疎結合 6 層設計"],
    ],
    col_ratios=[0.28, 0.72],
    note=("品質の生命線", "モバイル端末での音ズレ・フレーム落ちを防ぐため、NonAlloc 設計と責務分離が必須"),
)

# 4. slide_04_three_repos.png
c = deck.new_slide("3リポジトリ構成と正本ルール（Single Source of Truth）", "slide_04_three_repos.png")
repos = [
    ("① SymphonyKillChord", COLORS["MB"], "ゲーム本体リポジトリ\n・ランタイム / Editor / Training\n・DesignPhilosophy.md（写し）\n・CodeGuidelines.md（写し）"),
    ("② SymphonyFramework", COLORS["TEAL"], "複数作品向けの共通基盤\n・シーン遷移 / セーブ / Pause\n・サービスロケータ / サウンド基盤\n・第12章で詳しく学習"),
    ("③ PD（Notion 正本）", COLORS["PU"], "企画・仕様・設計・規約の唯一の正本\n・全仕様とコーディング規約\n・疑問時 / 矛盾時は必ず PD を正とする\n・口頭決定も PD 反映まで仮扱い"),
]
for idx, (title, col, body) in enumerate(repos):
    x = 80 + idx * 600
    bg = (253, 240, 232) if idx == 2 else COLORS["CARD"]
    c.box((x, 165, x + 560, 620), radius=18, fill=bg, outline=col, width=4)
    c.ctext(x + 280, 198, title, size=34, fill=col)
    c.wrapped_text(x + 36, 275, body, size=27, fill=COLORS["INK"], max_w=488, line_spacing=1.55, safe_y=605)
c.box((80, 660, 1840, 820), radius=16, fill=(248, 215, 215), outline=COLORS["NG"], width=3)
c.ctext(960, 692, "正本ルール：リポジトリ内の .md（CodeGuidelines.md / Docs/NotionSpecifications 等）はすべて PD の写し", size=30, fill=COLORS["NG"])
c.ctext(960, 748, "内容が矛盾した場合は、常に PD（Notion）を正としてチームへ報告・確認すること", size=28, fill=COLORS["INK"])
deck.save(c, "slide_04_three_repos.png")

# 5. slide_05_study_cycle.png
c = deck.new_slide("研修の進め方と「15分ルール」", "slide_05_study_cycle.png")
steps = ["1. 本文を読む", "2. サンプルコード確認", "3. ハンズオン演習", "4. 確認クイズ 15問"]
for idx, label in enumerate(steps):
    x = 80 + idx * 450
    c.box((x, 165, x + 390, 285), radius=16, fill=COLORS["CARD"], outline=ACC, width=3)
    c.ctext(x + 195, 206, label, size=30, fill=ACC)
    if idx < 3:
        c.ctext(x + 420, 205, "→", size=36, fill=COLORS["INK"])

c.box((80, 325, 1840, 825), radius=18, fill=(235, 242, 252), outline=ACC, width=4)
c.text((120, 355), "15分ルール：15分間自力で調べて進まなければ、遠慮なく質問する！", size=36, fill=ACC)
c.text((120, 415), "質問するときは以下の 4 点テンプレートを揃えて投稿する", size=28, fill=COLORS["MUTE"])
q_items = [
    ("① やりたかったこと", "どの章のどの機能・ゴールを達成しようとしていたか"),
    ("② やったこと", "実行した操作・書いたコード・試した手順"),
    ("③ 起きたこと", "Console のエラー全文やスクリーンショット（省略しない）"),
    ("④ 仮説・調べたこと", "自分なりの原因予想と、確認した PD やコード箇所"),
]
for i, (qh, qb) in enumerate(q_items):
    qx = 120 + (i % 2) * 840
    qy = 475 + (i // 2) * 165
    c.box((qx, qy, qx + 800, qy + 145), radius=14, fill=COLORS["CARD"], outline=COLORS["BORDER"], width=2)
    c.text((qx + 24, qy + 18), qh, size=30, fill=ACC)
    c.wrapped_text(qx + 24, qy + 66, qb, size=24, fill=COLORS["INK"], max_w=752, safe_y=qy + 140)
deck.save(c, "slide_05_study_cycle.png")

# 6. slide_06_prod_branches.png
deck.table_slide(
    "slide_06_prod_branches.png",
    "本番用ブランチ規則（チーム開発の基本）",
    ["ブランチ名", "用途", "直接コミット・扱い"],
    [
        ["main", "リリース済み安定版", "直接コミット禁止（develop からのみ統合）"],
        ["develop", "開発のメイン統合先", "直接コミット禁止（PR 経由のみ）"],
        ["feature/[段階]/[作業名]/[名前]", "個人の作業ブランチ", "開発・PR 提出元（各自で作業）"],
        ["feature/[段階]/[作業名]/master", "機能単位の統合用ブランチ", "直接コミット禁止（作業枝から PR 統合）"],
        ["hotfix/[Issue番号]", "緊急バグ修正ブランチ", "修正後 PR 経由で統合"],
    ],
    col_ratios=[0.36, 0.26, 0.38],
    note=("禁止事項", "main・develop・各 feature/.../master への直コミットは禁止"),
)

# 7. slide_07_training_branch.png
c = deck.new_slide("研修用ブランチ規則：1人1ブランチ・地続き進行", "slide_07_training_branch.png")
c.box((80, 165, 1840, 325), radius=18, fill=(235, 242, 252), outline=ACC, width=4)
c.ctext(960, 195, "研修専用ブランチ名：feature/training/<自分の名前>", size=42, fill=ACC)
c.ctext(960, 260, "例：feature/training/yamada（最新の develop から第0章で 1 本だけ作成）", size=30, fill=COLORS["INK"])

c.box((80, 360, 1840, 610), radius=18, fill=COLORS["CARD"], outline=COLORS["BORDER"], width=3)
c.text((120, 388), "第0章から第16章までブランチを切り替えずにコミットを積んで進める", size=32, fill=COLORS["INK"])
chs = ["[Ch00] メモ", "[Ch01] Rotator", "[Ch02] 分離", "[Ch04] DI", "[Ch08] 6層", "[Ch16] TD課題"]
for i, ch in enumerate(chs):
    bx = 115 + i * 285
    c.box((bx, 470, bx + 250, 560), radius=12, fill=(235, 246, 250), outline=COLORS["TEAL"], width=2)
    c.ctext(bx + 125, 498, ch, size=24, fill=COLORS["TEAL"])
    if i < len(chs) - 1:
        c.ctext(bx + 267, 496, "→", size=28, fill=COLORS["MUTE"])

c.box((80, 645, 1840, 820), radius=16, fill=(248, 215, 215), outline=COLORS["NG"], width=4)
c.ctext(960, 680, "絶対ルール：研修用ブランチは develop・main へ絶対にマージしない！", size=36, fill=COLORS["NG"])
c.ctext(960, 745, "レビュー用に PR を出した場合も、マージせず完了後にクローズする", size=28, fill=COLORS["INK"])
deck.save(c, "slide_07_training_branch.png")

# 8. slide_08_git_steps.png
deck.code_slide(
    "slide_08_git_steps.png",
    "ブランチ作成手順（Git CLI）と空 push 禁止",
    [
        "// 1. 最新の develop を取得",
        "git checkout develop",
        "git pull origin develop",
        "",
        "// 2. 自分の研修用ブランチを作成",
        "git checkout -b feature/training/yamada",
        "",
        "// 3. コミットを作ってから初めて push する",
        "git add Assets/Training/Notes/memo.md",
        "git commit -m \"[Ch00] 研修メモ追加\"",
        "git push -u origin feature/training/yamada",
    ],
    notes=[
        ("空 push は禁止！", "コミット 0 件のまま push してはいけない", COLORS["NG"]),
        ("理由① ゴミブランチ", "差分ゼロのリモートブランチが乱立する"),
        ("理由② PR 不可", "変更差分がなく PR も作成できない"),
        ("SourceTree でも同様", "フェッチ→最新developプル→分岐→コミット後push"),
    ],
    hl={8, 9, 10},
)

# 9. slide_09_handson.png
deck.table_slide(
    "slide_09_handson.png",
    "ハンズオン演習：ブランチ作成＆起動確認",
    ["項目", "前提状態・手順"],
    [
        ["ブランチ", "最新の develop から feature/training/<自分の名前> を作成"],
        ["確認シーン", "Assets/Training/Scenes/TrainingSandbox.unity を開く"],
        ["作業領域", "Assets/Training/ 配下のみ（基礎は Scenes/Basics/ と Workspace/Ch01〜05/）"],
        ["手順① 起動確認", "TrainingSandbox を再生し、Console エラー 0 件を確認"],
        ["手順② メモコミット", "Assets/Training/Notes/ にメモを作成し [Ch00] 研修メモ追加 でローカルコミット"],
        ["完了条件", "develop へマージせず、自分の研修ブランチに 1 コミット積まれた状態"],
    ],
    col_ratios=[0.24, 0.76],
)

# 10. slide_10_quiz_summary.png
deck.compare_slide(
    "slide_10_quiz_summary.png",
    "第0章 まとめ と 確認クイズ",
    {
        "title": "第0章のまとめ",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "全17章が地続き、作業は Assets/Training/ で安全に行う",
            "唯一の正本は PD（Notion）。リポジトリ .md はその写し",
            "15分詰まったら 4 点テンプレートで質問する",
            "feature/training/<名前> 1本で進め develop マージ厳禁",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第0章末の確認クイズ 15 問に挑戦する",
            "正本ルール・15分ルール・空 push 禁止を定着させる",
            "次回 PRG-01: 第1章 MonoBehaviour を知る",
            "ライフサイクルとプロジェクト規約 4 点を解説！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
