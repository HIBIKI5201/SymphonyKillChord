"""PRG-19 プログラマー実践⑦ クライアント部門1週間実践課題の進め方と発表のコツ 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "実践⑦ TD課題と発表攻略", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "1 週間実践課題の進め方と発表",
    "PRG-19 / タワーディフェンス設計深掘り・仕様精査・発表のコツ",
    series="プログラマー実践⑦",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. feature/training 地続き・隔離環境と 5 日間＋発表の流れ",
        "2. TD 仕様の要点と「仕様精査（ツッコミ）」の重要性",
        "3. 全 6 レイヤー設計と責任連鎖パターンの適用",
        "4. 発表資料・評価軸・相談とディスカッションのコツ",
    ],
)

# 3. 19-1_training_overview.png
deck.table_slide(
    "19-1_training_overview.png",
    "1 週間実践課題の基本ルールと隔離配置先",
    ["項目", "内容"],
    [
        ["期間・稼働", "開発 5 日間 ＋ 翌日発表（合計 24 時間想定）"],
        ["ブランチ", "feature/training/<自分の名前> 地続き（develop 厳禁）"],
        ["シーン", "Assets/Training/Scenes/Capstone/TowerDefenseCapstone.unity"],
        ["コード配置", "Assets/Training/Scripts/Capstone/（全 6 レイヤー）"],
        ["正本・AI", "全正本は PD（Notion） / AI 全面 OK（説明責任必須）"],
    ],
    col_ratios=[0.24, 0.76],
)

# 4. 19-2_true_goal.png
deck.compare_slide(
    "19-2_true_goal.png",
    "研修の本当のゴール（OK / NG の考え方）",
    {
        "title": "NG：全機能を突貫で動かす",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "期限に焦ってレイヤー構造が崩壊",
            "ゴリ押しコードで説明不能になる",
            "見た目の完成だけを優先する",
        ],
    },
    {
        "title": "OK：設計に沿った理解を優先",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "全機能の完成は不要",
            "「アーキテクチャに沿った 1 機能」でも OK",
            "仕様・設計を自分の言葉で説明できる",
        ],
    },
)

# 5. 19-3_5day_roadmap.png
deck.table_slide(
    "19-3_5day_roadmap.png",
    "おすすめの 5 日間 ＋ 発表日ロードマップ（24h）",
    ["日程", "重点タスク"],
    [
        ["Day 1", "ブランチ・隔離環境確認、PD 正本での仕様精査とツッコミ"],
        ["Day 2", "Domain 層（Entity / VO / Calculator）＋ EditMode テスト"],
        ["Day 3", "Application 層（ユースケース・ダメージパイプライン）"],
        ["Day 4", "Adaptor / View / UI・Composition 結線"],
        ["Day 5", "動作確認・引継ぎレベルの発表資料作成"],
        ["Day 6", "5〜10 分発表＆ディスカッション"],
    ],
    col_ratios=[0.16, 0.84],
)

# 6. 19-4_td_spec_summary.png
deck.table_slide(
    "19-4_td_spec_summary.png",
    "タワーディフェンス（クラロワ風）仕様の要点",
    ["項目", "仕様概要"],
    [
        ["マップ", "10m×20m・中央に幅 4m 川・左右 3m に幅 2m 橋 ×2"],
        ["城", "上下 7.5m に 3m×3m の城（HP 1000・Box 表現）"],
        ["兵力", "最大 10・毎秒 1 回復 / ユニット 5 種（コスト 2〜4）"],
        ["ミニオン", "歩兵赤 / 弓兵緑 / 盾兵青（Capsule 表現）"],
        ["ダメージ式", "攻撃力 × クリティカル倍率 ÷ 防御力（弓 25% HS 2倍）"],
    ],
    col_ratios=[0.22, 0.78],
)

# 7. 19-5_ubiquitous_language.png
deck.table_slide(
    "19-5_ubiquitous_language.png",
    "ユビキタス言語の英名厳守チェック",
    ["日本語", "指定英名（厳守）", "日本語", "指定英名（厳守）"],
    [
        ["陣営", "Side", "歩兵", "Fighter"],
        ["城", "Castle", "弓兵", "Archer"],
        ["ユニット", "Unit", "盾兵", "Warrior"],
        ["ミニオン", "Character（Minion不可）", "防御力", "Defence（英綴り）"],
        ["体力", "Health", "—", "独自命名を避ける"],
    ],
    col_ratios=[0.18, 0.34, 0.18, 0.30],
)

# 8. 19-6_spec_scrutiny.png
deck.bullets_slide(
    "19-6_spec_scrutiny.png",
    "「仕様精査（容赦ないツッコミ）」も PG の仕事",
    [
        ("① 表記ゆれ・誤字の発見", "例：「幅 2m の端」（橋の誤字）などを実装前に報告"),
        ("② 未定義ルールの洗い出し", "城の防御力・ダメージ小数点処理（切捨/四捨五入）等"),
        ("③ 挙動の曖昧さ確認", "同距離ターゲット優先度や橋上渋滞時の挙動"),
        ("④ パラメータ初期値", "移動速度・攻撃距離のグローバル倍率の初期値"),
    ],
)

# 9. 19-7_layer_design.png
deck.table_slide(
    "19-7_layer_design.png",
    "Capstone 全 6 レイヤー設計の組み立て方",
    ["レイヤー", "主な実装内容"],
    [
        ["Domain", "Character / Castle Entity、VO（最低値ガード）、Calculator"],
        ["Application", "兵力回復・召喚・敵 AI・戦闘ユースケース・Pipeline"],
        ["Adaptor", "カード UI・兵力ゲージの Controller / Presenter / VM"],
        ["View / Infra", "Capsule / Box 描画、マスターデータ SO"],
        ["Composition", "全体 DI 結線（本番 Assets/Scripts/Runtime を参考可）"],
    ],
    col_ratios=[0.24, 0.76],
)

# 10. 19-8_chain_of_responsibility.png
deck.code_slide(
    "19-8_chain_of_responsibility.png",
    "責任連鎖パターン（Chain of Responsibility）適用例",
    [
        "// 本番 AttackPipeline / IAttackStep と同構造",
        "var pipeline = new DamagePipeline(new IDamageStep[] {",
        "    new BaseAttackStep(),          // ① 基本攻撃力",
        "    new CriticalStep(),            // ② クリティカル判定",
        "    new ArcherHeadshotStep(),      // ③ 弓兵 25% で 2倍",
        "    new DefenceMitigationStep(),   // ④ 防御力減衰",
        "});",
        "// 数式本体は Domain Calculator へ委譲",
        "float damage = pipeline.Execute(in context);",
    ],
    notes=[
        ("拡張性", "盾兵の弓半減等も Step を 1 つ差し込むだけ", COLORS["OK"]),
        ("純粋計算", "各 Step の数式は Calculator + EditMode 検証"),
    ],
    hl={2, 3, 4, 5},
)

# 11. 19-9_presentation_guide.png
deck.bullets_slide(
    "19-9_presentation_guide.png",
    "発表資料と VC 発表（5〜10 分）のコツ",
    [
        ("① 資料は Notion / Markdown 推奨", "別の PG に引継ぎ可能なレベルで Mermaid 図・スクショを載せる"),
        ("② つまづき・悩みを率直に話す", "結果が上手くいったことだけでなく判断の過程を共有"),
        ("③ 失敗・未完成も大歓迎", "「諦めてゴリ押しした」「実装できなかった」も貴重な知見"),
    ],
)

# 12. 19-10_evaluation_and_chat.png
deck.table_slide(
    "19-10_evaluation_and_chat.png",
    "発表する 3 つの目的と相談のコツ",
    ["目的 / コツ", "内容"],
    [
        ["① 研修生の学び", "難しい部分・ややこしい部分を言語化して再認識"],
        ["② 理解度の確認", "現クライアント PG がつまずき箇所を把握し支援"],
        ["③ 設計改善の材料", "研究開発部門が現場の率直な意見を取り入れる"],
        ["相談のコツ", "一人で抱え込まず、規約・設計の改善案もどんどん報告"],
    ],
    col_ratios=[0.28, 0.72],
)

# 13. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：1 週間実践課題を活かす 4 つのカギ",
    [
        "1. 隔離環境で「アーキテクチャに沿った説明可能な実装」を目指す",
        "2. ユビキタス言語厳守 ＋ 仕様書への容赦ないツッコミ",
        "3. 全 6 レイヤー・責任連鎖パターン・Domain Calculator を活用",
        "4. たくさん相談し、悩み・失敗・改善提案を堂々と発表する",
    ],
)

# 14. credit.png
deck.credit_slide("credit.png")
deck.verify_all()
