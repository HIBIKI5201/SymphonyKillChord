"""PLN-04 プランナー研修④：ステージ構成・StageNodeAsset・レベルデザイン方針 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "PLN-04 プランナー研修④", accent=ACC, strict=True)

deck.title_slide("title.png", "ステージ構成とレベルデザイン", "PLN-04 / StageNodeAsset・拍子解放・体験版差分・報酬（約12分）", series="プランナー研修④")
deck.bullets_slide("01_agenda.png", "本動画のゴールと 4 章構成", [
    "1. StageNodeAsset の現行 4 分割とステージ遷移",
    "2. レベルデザイン方針（序盤 4/8 → 中盤 3/6 拍子）",
    "3. チュートリアルと体験版 / リリース版仕様の差分",
    "4. ミッション・報酬設計の注意点",
])
deck.table_slide("02_stage_asset_split.png", "旧 StageNodeAsset → 現行 4 アセット分割", ["アセット", "役割"], [
    ["BattleStageAsset", "バトル 1 ステージ分の定義"],
    ["ScenarioStageAsset", "シナリオ 1 話分の定義"],
    ["StageBindAsset", "2 つのステージ間の遷移接続定義"],
    ["StageTreeAsset", "ステージツリー全体とレイアウト管理"],
], col_ratios=[0.32, 0.68])
deck.table_slide("03_stage_bind_and_tree.png", "StageBindAsset 進行モードと検証", ["項目", "内容"], [
    ["ManualSelection (灰線)", "プレイヤーが手動でステージを選択"],
    ["AutoAdvance (緑線)", "クリア後に次ステージへ自動進行"],
    ["StageTreeAsset", "自動レイアウト ＋ OnValidate() 検証 7 項目"],
], col_ratios=[0.36, 0.64])
deck.bullets_slide("03-1_stagetree_graph_demo.png", "StageTreeAsset グラフプレビュー操作", [
    ("① 線色で遷移確認", "緑線＝AutoAdvance ／ 灰線＝ManualSelection"),
    ("② ノードクリック", "各 BattleStageAsset へ直接ジャンプして詳細確認"),
    ("③ ID 参照確認", "EnemyWaveDefinitionId / MissionDefinitionId を検証"),
])
deck.bullets_slide("04_level_design_policy.png", "レベルデザイン方針の全体像", [
    ("初心者配慮", "リズム外でも行動可（キルコード不発でやや不利になる設計）"),
    ("段階的解放", "序盤 4・8 拍子 → 中盤 3・6 拍子と複雑入力を解放"),
    ("上級者向け", "上級キルコード・エンドレスミッション（未実装明記）"),
])
deck.table_slide("05_beat_colors_and_tutorial.png", "6 拍子カラー対応表とチュートリアル導線", ["拍子", "カラー", "拍子", "カラー"], [
    ["4 拍", "緑", "1 拍", "紫"],
    ["8 拍", "橙", "3 拍", "水色"],
    ["2 拍", "青", "6 拍", "黄"],
], col_ratios=[0.20, 0.30, 0.20, 0.30], note=("安全設計", "被ダメ 100% 軽減・練習中攻撃力 0 倍・1.5 秒ロックで確実に成功体験を作る"))
deck.bullets_slide("05-1_tutorial_play_demo.png", "チュートリアル戦闘の流れ", [
    ("① Triad 無線 ＋ ポップアップ", "操作と指定拍子を視覚的に誘導"),
    ("② スキル 0 練習", "4 → 4 → 4 の基本キルコード発動を体験"),
    ("③ スキル 13 練習", "2 → 8 → 8 の複合拍子発動へステップアップ"),
])
deck.compare_slide("06_demo_vs_release.png", "体験版（TGS 2026）vs 製品版差分",
    {"title": "体験版（Demo）", "color": ACC, "bg": (235, 242, 252), "lines": [
        "展示向け: タイマー/リセット ON", "配布向け: タイマー/リセット OFF", "3 ミッション限定・スキル 2/3 ロック",
    ]},
    {"title": "製品版（Release）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "全ステージ・全スキルを開放", "チュートリアルは体験版を正 (#2075)", "差分は適用範囲を明記して管理",
    ]})
deck.table_slide("07_mission_design.png", "MissionDefinitionAsset の構成と落とし穴", ["項目", "内容・注意点"], [
    ["基本構成", "クリア条件・失敗条件・サブミッション 3 件"],
    ["評価ランク", "達成状況に応じて C / B / A / S を算出"],
    ["落とし穴", "ID 重複・空欄エラー・評価 ID 入れ替わりに注意"],
], col_ratios=[0.26, 0.74])
deck.compare_slide("08_reward_design.png", "報酬設定：旧形式 vs 新形式",
    {"title": "旧形式（移行用）", "color": COLORS["MUTE"], "bg": (245, 245, 248), "lines": [
        "RewardSkillBuildPoint", "RewardSkillUnlockPoint", "個別フィールド固定で拡張性が低い",
    ]},
    {"title": "新形式（推奨）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "初回クリア報酬 ＋ 成功報酬（毎回）", "リソース ID × 数量リストで柔軟管理", "名称は「解放ポイント」に統一",
    ]})
deck.bullets_slide("summary.png", "本日のまとめ（プランナー研修全 4 回完了）", [
    "1. StageNodeAsset は役割ごとに 4 アセットへ分割管理",
    "2. 序盤 4/8 拍子 → 中盤 3/6 拍子の段階的レベルデザイン",
    "3. チュートリアルは体験版正本（#2075）、差分を明記",
    "4. ミッション ID 重複チェックと報酬新形式（「解放ポイント」）徹底",
])
deck.credit_slide("credit.png")
deck.verify_all()
