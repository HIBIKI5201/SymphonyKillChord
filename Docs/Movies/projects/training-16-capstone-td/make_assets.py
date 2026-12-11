"""PRG-16 第16章 最終実践課題 動画素材（assets/ のスライド画像）を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "第16章 最終実践課題", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "第16章 最終実践課題：タワーディフェンス開発",
    "PRG-16 / クラロワ風タワーディフェンス設計・実装ガイド",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4 章構成）",
    [
        ("1. 課題の目的・期間と隔離環境のルール", "5日間＋発表・feature/training・Assets/Training/・PD正本"),
        ("2. タワーディフェンスのゲーム仕様全体像", "マップ・城・兵力ゲージ・ユニット5種・ダメージ計算式"),
        ("3. ユビキタス言語と全 6 レイヤー配置設計", "Character / Defence 等の英名厳守と Capstone 構成"),
        ("4. 仕様精査・相談と最終日発表の基本", "仕様漏れ報告・積極相談・引継ぎ資料と 5〜10 分発表"),
    ],
)

# 3. 16-1_overview_and_env.png
deck.table_slide(
    "16-1_overview_and_env.png",
    "最終実践課題の基本ルールと隔離環境",
    ["項目", "ルール・配置先"],
    [
        ["期間・稼働", "開始日含め 5 日間開発 ＋ 翌日発表（合計 24 時間想定）"],
        ["Git ブランチ", "feature/training/<自分の名前> 地続き進行（develop マージ厳禁）"],
        ["シーン", "Assets/Training/Scenes/Capstone/TowerDefenseCapstone.unity"],
        ["コード", "Assets/Training/Scripts/Capstone/（0.Foundation〜6.Composition）"],
        ["素材・プレハブ", "Assets/Training/Arts/Capstone/・Prefabs/Capstone/・ScriptableObjects/"],
        ["正本ルール", "仕様・規約・設計すべて PD（Notion）が唯一の正本（.md は写し）"],
    ],
    col_ratios=[0.24, 0.76],
)

# 4. 16-2_true_purpose_ai.png
deck.compare_slide(
    "16-2_true_purpose_ai.png",
    "課題の本当のゴール と AI 活用の原則",
    {
        "title": "NG: 突貫実装・丸投げ",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "期限に焦りレイヤー無視で全部作ろうとする",
            "AI 生成コードを説明できないまま提出する",
            "仕様の矛盾や漏れに気づいても放置する",
        ],
    },
    {
        "title": "OK: 設計実践・説明責任",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "完璧にアーキテクチャに沿った 1 機能だけでも可",
            "仕様・設計思想・コード規定の理解深化が目的",
            "IDE 自由・AI 全面許可（全実装を自分の言葉で説明）",
        ],
    },
)

# 5. 16-3_map_and_loop.png
deck.table_slide(
    "16-3_map_and_loop.png",
    "マップ寸法・UI・ゲームループ仕様",
    ["要素", "仕様・数値"],
    [
        ["シーン構成", "1 シーン完結（タイトル UI / インゲーム / リザルト UI を含む）"],
        ["マップ・川・橋", "平坦 横10m×縦20m、中央に幅4mの川、左右3m位置に幅2mの橋×2"],
        ["城 (Castle)", "上下7.5m位置に 3m×3m（Box、HP 1000、破壊で勝敗決定）"],
        ["スポーン地点", "城から中央へ 2.5m 地点を中心に半径 1m 以内でランダム生成"],
        ["UI・兵力ゲージ", "下部 1:2 カード横並び＋兵力ゲージ（最大10・毎秒1回復・数値表示）"],
        ["敵 AI 召喚", "敵も同じ兵力ルールで、ランダム選択ユニットのコストが溜まり次第召喚"],
    ],
    col_ratios=[0.24, 0.76],
)

# 6. 16-4_units_and_minions.png
deck.table_slide(
    "16-4_units_and_minions.png",
    "ユニット 5 種とミニオン（Character）3 種の仕様",
    ["種別", "名称・視覚", "パラメータ・構成"],
    [
        ["ユニット (コスト2)", "歩兵分隊", "歩兵 × 5"],
        ["ユニット (コスト3)", "弓兵分隊 / 盾兵分隊", "弓兵 × 3 / 盾兵 × 3"],
        ["ユニット (コスト4)", "前線小隊 / 進撃小隊", "歩兵×3+盾兵×2 / 弓兵×2+盾兵×2"],
        ["歩兵 (Fighter)", "Capsule（赤）", "HP100 防20 速5 攻20 距2 攻速2 クリ20% 倍2.0"],
        ["弓兵 (Archer)", "Capsule（緑）", "HP50 防10 速4 攻30 距10 攻速1.5 クリ30% 倍2.5"],
        ["盾兵 (Warrior)", "Capsule（青）", "HP300 防50 速2 攻5 距1 攻速1 クリ10% 倍1.5"],
    ],
    col_ratios=[0.24, 0.28, 0.48],
    note=("最低値と倍率", "HP・防御・速度・クリ倍の最低値は 1、他は 0。移動速度と攻撃距離はグローバル倍率変更可"),
)

# 7. 16-5_combat_formula.png
deck.code_slide(
    "16-5_combat_formula.png",
    "戦闘システムとダメージ計算式",
    [
        "// 基本ダメージ計算式",
        "総ダメージ = 攻撃者の攻撃力 * (クリティカル成功時 ? クリティカル倍率 : 1f)",
        "             / 防御者の防御力;",
        "",
        "// 弓兵（Archer）専用ルール",
        "// 固定確率 25% でヘッドショット発生 → ダメージ 2 倍",
        "if (isArcher && isHeadshot)",
        "{",
        "    totalDamage *= 2f;",
        "}",
    ],
    notes=[
        ("ターゲット選択", "最も近い他陣営の相手（敵 Character または敵 Castle）へ向かう"),
        ("最低値ガード", "防御力・HP・速度・クリ倍は最低 1（ゼロ除算を型で防止）", COLORS["OK"]),
        ("純粋計算", "1.Domain の Calculator で副作用なく実装するとテスト容易", COLORS["OK"]),
    ],
    hl={1, 2, 6, 8},
)

# 8. 16-6_ubiquitous_language.png
deck.table_slide(
    "16-6_ubiquitous_language.png",
    "ユビキタス言語の英名厳守（最重要チェック）",
    ["日本語", "指定英名", "日本語", "指定英名"],
    [
        ["陣営", "Side (Player / Enemy)", "体力 / 防御力", "Health / Defence（c綴り！）"],
        ["城", "Castle", "移動速度", "MoveSpeed"],
        ["ユニット", "Unit", "攻撃力 / 攻撃距離", "AttackPower / AttackRange"],
        ["ミニオン", "Character（Minion 禁止）", "攻撃速度", "AttackSpeed"],
        ["歩兵 / 弓兵 / 盾兵", "Fighter / Archer / Warrior", "クリ率 / 倍率", "CriticalChance / CriticalDamage"],
    ],
    col_ratios=[0.18, 0.32, 0.18, 0.32],
    note=("要注意ポイント", "ミニオンは Character、防御力はイギリス綴りの Defence を必ず使用する"),
)

# 9. 16-7_capstone_six_layers.png
deck.table_slide(
    "16-7_capstone_six_layers.png",
    "Assets/Training/Scripts/Capstone/ 全 6 レイヤー設計ガイド",
    ["レイヤー", "主な配置クラス・責務"],
    [
        ["1. Domain", "Character / Castle Entity、最低値ガード VO、ダメージ Calculator"],
        ["2. Application", "兵力回復・召喚・敵 AI・戦闘ユースケース、Repository 契約"],
        ["3. Adaptor", "カード UI・兵力ゲージの Controller / Presenter、NonAlloc DTO"],
        ["4. View", "Capsule / Box 描画、UI 表示、R3 ViewModel"],
        ["5. Infrastructure", "ユニット・ミニオン設定 SO、グローバル倍率設定アセット"],
        ["6. Composition", "DI 結線・Partitura 登録解除（ビジネスロジック禁止）"],
    ],
    col_ratios=[0.24, 0.76],
)

# 10. 16-8_scrutiny_and_demo.png
deck.bullets_slide(
    "16-8_scrutiny_and_demo.png",
    "仕様精査・積極的な相談と最終日発表の心構え",
    [
        ("① 仕様精査もクライアント PG の仕事", "曖昧な点・指定漏れ・表記ゆれを見つけたら推測で埋めず即報告する"),
        ("② 一人で抱え込まず積極的に相談", "現メンバーや他研修生と設計相談・ディスカッションし、規約改善案も共有する"),
        ("③ 最終日発表は引継ぎレベルの資料＋5〜10分", "Mermaid 図・スクショ・参考コードを用意し、悩み・つまずき・結果も率直に共有（深掘りは PRG-19 へ）"),
    ],
)

# 11. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：最終実践課題を成功させる 4 つの柱",
    [
        ("① 隔離環境・地続きブランチ・PD 正本", "feature/training/<名前> と Assets/Training/.../Capstone を厳守する"),
        ("② 全機能より説明可能なアーキテクチャ", "極論 1 機能でも、6 レイヤーに沿って意図を説明できる実装を優先"),
        ("③ 仕様数値・計算式・ユビキタス言語", "Character / Defence 等の英名と最低値・計算式を正確に守る"),
        ("④ 仕様精査と相談・堂々とした共有", "疑問は即報告し、悩みや学びを含めて最終日に発表する"),
    ],
)

deck.credit_slide()
deck.verify_all()
