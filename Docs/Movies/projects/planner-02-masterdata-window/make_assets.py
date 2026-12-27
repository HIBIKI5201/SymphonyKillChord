"""PLN-02 プランナー研修②：PlannerMasterDataWindowとマスターデータ運用 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "PLN-02 プランナー研修②", accent=ACC, strict=True)

deck.title_slide(
    "title.png",
    "MasterDataWindow とデータ運用",
    "PLN-02 / 画面構成・5種データ編集・未実装トラップ・Git連携（約15分）",
    series="プランナー研修②",
)
deck.bullets_slide(
    "01_agenda.png",
    "本動画のゴールと 4 章構成",
    [
        "1. PlannerMasterDataWindow の起動と画面構成",
        "2. スキル・状態効果・敵・ステージ・ミッション編集手順",
        "3. 仕様書とマスターデータの整合確認（未実装の罠）",
        "4. 変更後の動作確認・Git コミットフロー",
    ],
)
deck.table_slide(
    "02_masterdata_overview.png",
    "マスターデータの保存先と Addressables グループ",
    ["区分 / グループ", "保存場所・役割"],
    [
        ["Master / Demo", "Assets/Level/Data/Master/ および Demo/"],
        ["GameData.Shared", "製品版・体験版の両方で使う共通データ"],
        ["GameData.Release", "製品版のみに収録されるデータ"],
        ["GameData.Demo", "体験版のみに収録されるデータ"],
    ],
    col_ratios=[0.30, 0.70],
)
deck.bullets_slide(
    "03_window_layout.png",
    "PlannerMasterDataWindow の 3 ペイン構成",
    [
        ("起動メニュー", "Window / KillChord / PlannerMasterDataWindow"),
        ("上部ツールバー", "Variant（Release/Demo）・Search・Sort・Refresh"),
        ("左：Page サイドバー", "スキル・敵・ステージなど 7 種のカテゴリ切替"),
        ("中・右：詳細ペイン", "Source Assets / Collections タブと Items 一覧"),
    ],
)
deck.bullets_slide(
    "03-1_window_open_demo.png",
    "起動・検索・Collection 操作の流れ",
    [
        ("① メニューから起動", "Window > KillChord > PlannerMasterDataWindow"),
        ("② Variant / Search 確認", "対象 Variant を選び、検索欄で目的データを絞り込み"),
        ("③ 編集と追加", "Inspector 自動選択で値を編集／Collections で追加・解除"),
    ],
)
deck.table_slide(
    "04_dataid_rules.png",
    "DataID の仕組みと 3 つの鉄則",
    ["鉄則", "内容・理由"],
    [
        ["後から改名禁止", "文字列 ID を変えるとハッシュと参照が壊れる"],
        ["重複禁止", "同一 Collection 内で同じ DataID は使用不可"],
        ["数値 ID 編集禁止", "_hashId は自動生成される実行時キー"],
    ],
    col_ratios=[0.28, 0.72],
    note=("確認手段", "Inspector プレビューと Project カラーバッジで登録状態をチェック"),
)
deck.table_slide(
    "05_skill_and_status.png",
    "スキル・状態効果データの編集フロー",
    ["アセット / データ", "役割"],
    [
        ["SkillTemplateAsset", "スキルの効果パラメータ・入力パターン本体"],
        ["OutGameSkillRepository", "アウトゲーム側で参照するスキル登録表"],
        ["SkillNodeData / BindData", "スキルツリー上のノード配置と接続定義"],
        ["InitialSkillLoadout", "ゲーム開始時の初期装備構成"],
    ],
    col_ratios=[0.36, 0.64],
    note=("状態効果", "再付与ポリシー 5 種（上書き・加算・延長・無視 等）を意識して設定"),
)
deck.bullets_slide(
    "05-1_skill_edit_demo.png",
    "スキル編集時の操作ポイント",
    [
        ("① Skill Tree / Skill 選択", "対象スキル（例：Skill00 / Skill04）を一覧から選択"),
        ("② Inspector でパラメータ確認", "効果値・入力パターン・再付与ポリシーを調整"),
        ("③ 影響範囲の確認", "参照元 Node や Loadout との整合をチェック"),
    ],
)
deck.table_slide(
    "06_enemy_and_attack.png",
    "敵・ウェーブ・攻撃アセットの依存関係",
    ["階層", "主なアセット"],
    [
        ["ウェーブ定義", "EnemyWaveDefinitionAsset（出現数・配置）"],
        ["敵本体定義", "EnemyDefinitionAsset → Character / Move / Music"],
        ["攻撃定義", "AttackDefinitionAsset → AttackSpec / Pipeline"],
    ],
    col_ratios=[0.26, 0.74],
)
deck.bullets_slide(
    "06-1_enemy_preview_demo.png",
    "Inspector プレビューの活用",
    [
        ("Character レーダーグラフ", "HP・攻撃・速度などのバランスを視覚比較"),
        ("Wave スポーンマップ", "スライダー操作で時間ごとの出現位置を確認"),
        ("Refresh Map ボタン", "編集後の最新配置を即座にプレビュー反映"),
    ],
)
deck.table_slide(
    "07_stage_and_mission.png",
    "ステージ・ミッション定義の必須項目",
    ["種類", "主なアセット・必須ポイント"],
    [
        ["ステージ", "BattleStage / ScenarioStage / StageBind / StageTree"],
        ["ミッション", "クリア条件・失敗条件・サブミッション 3 件"],
        ["敵キー", "EnemyMissionKeyAsset（未設定は起動時例外に注意）"],
    ],
    col_ratios=[0.22, 0.78],
)
deck.compare_slide(
    "08_planner_vs_engineer.png",
    "プランナー完結 vs 要エンジニア作業",
    {
        "title": "プランナー単独で完結",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "既存パラメータの数値調整",
            "既存種別でのデータ追加",
            "Stage / Skill Bind 接続とタイミング調整",
        ],
    },
    {
        "title": "要エンジニア（相談必須）",
        "color": ACC,
        "bg": (253, 240, 232),
        "lines": [
            "新スキル効果・新 IAttackStep の実装",
            "新しい敵種別や UI レイアウト変更",
            "Addressables Group 構成の変更",
        ],
    },
)
deck.table_slide(
    "09_unimplemented_traps.png",
    "仕様書とマスターデータの 4 大トラップ",
    ["項目", "注意点"],
    [
        ["敵基礎ダメージ", "コード側で固定値 10 になっている箇所に注意"],
        ["スキル Lv 上限", "コスト 1 固定（#2063）など未反映項目あり"],
        ["スキル 7", "Ignore 設定が無視される箇所がある"],
        ["報酬形式", "新形式移行中（#1987）のため現状実装を確認"],
    ],
    col_ratios=[0.28, 0.72],
)
deck.bullets_slide(
    "10_verify_and_git.png",
    "変更後の動作確認 ＆ Git コミット手順",
    [
        ("① 保存とエラー確認", "自動保存を確認し、Console エラー 0 件をチェック"),
        ("② PlayMode 確認", "実際に動かして KillChordDebugger でも値を検証"),
        ("③ Git 同期・ペアコミット", "master から pull → .asset と .asset.meta を同時コミット"),
        ("④ PR 作成", "変更した数値・確認結果を記載して提出"),
    ],
)
deck.bullets_slide(
    "10-1_sourcetree_meta.png",
    "SourceTree で .asset と .meta をペア確認",
    [
        ("① ファイルステータス確認", "編集・新規作成した .asset と対になる .asset.meta を確認"),
        ("② 両方をステージ", "片方だけコミットすると参照切れ（Missing）事故に"),
        ("③ コミット ＆ Push", "「何のバランスをどう変えたか」を簡潔に書いて Push"),
    ],
)
deck.bullets_slide(
    "summary.png",
    "本日のまとめ（次は PLN-03 へ）",
    [
        "1. PlannerMasterDataWindow は 3 ペイン構成で安全に編集",
        "2. DataID 改名・重複・数値編集は厳禁",
        "3. 仕様書と実コードの「未実装・固定値」トラップを必ず確認",
        "4. Play 検証後、.asset と .meta をペアでコミット＆PR",
    ],
)
deck.credit_slide("credit.png")
deck.verify_all()
