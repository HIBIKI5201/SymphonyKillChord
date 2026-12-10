"""PRG-14 プログラマー実践② 音楽同期システムとリズム判定 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "実践② 音楽同期・リズム判定", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "音楽同期システムとリズム判定",
    "PRG-14 / CRIWARE BeatSync・ソフト補正・6拍子判定・装備BGM切替",
    series="プログラマー実践②",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4 章構成）",
    [
        ("1. CRIWARE BeatSync と MusicSync 構成", "Order 200 初期化・DefaultExecutionOrder(-900) の駆動構造"),
        ("2. 拍回数・累積理論時刻とソフト補正", "クロック誤差吸収とワープしない滑らか同期"),
        ("3. リズム判定・クオンタイズ・入力連携", "BPM 84 共通仕様・6 拍子テーブル・8/6 等分グリッド"),
        ("4. 装備 BGM 切替と Battle ⇄ Music 境界分離", "CRI セレクター切替・Order 250・循環依存ゼロ設計 (D01)"),
    ],
)

# 3. 14-1_musicsync_arch.png
deck.table_slide(
    "14-1_musicsync_arch.png",
    "MusicSync 全体構成（Composition 〜 View）",
    ["クラス", "レイヤー / 属性", "責務"],
    [
        ["MusicSyncInitializer", "Composition (Order 200)", "Partitura.Register で MusicSyncModuleContainer を登録"],
        ["MusicSyncView", "View (ExecutionOrder -900)", "毎フレーム最初に再生時刻取得と BGM 再生指示を処理"],
        ["MusicSyncController", "Adaptor", "Tick(playbackTime, unscaledDeltaTime) を中継"],
        ["MusicSyncService / State", "Application / Domain", "拍数・理論時刻の計算、ソフト補正、CurrentBeatRx 更新"],
    ],
    col_ratios=[0.28, 0.28, 0.44],
)

# 4. 14-2_musicsync_view_code.png
deck.code_slide(
    "14-2_musicsync_view_code.png",
    "MusicSyncView の毎フレーム駆動コード",
    [
        "[DefaultExecutionOrder(-900)]",
        "public sealed class MusicSyncView : MonoBehaviour",
        "{",
        "    private void Start()",
        "    {",
        "        _musicViewModel.CueName",
        "            .Subscribe(PlayBgm)",
        "            .RegisterTo(destroyCancellationToken);",
        "    }",
        "",
        "    private void Update()",
        "    {",
        "        _musicSyncController.Tick(_musicPlayer.Time, Time.unscaledDeltaTime);",
        "    }",
        "}",
    ],
    notes=[
        ("ExecutionOrder(-900)", "戦闘や UI より最優先で拍を更新", COLORS["OK"]),
        ("unscaledDeltaTime", "ポーズやヒットストップの影響を回避", COLORS["OK"]),
        ("RegisterTo(token)", "破棄時の購読解除漏れを防止", COLORS["OK"]),
    ],
    hl={0, 7, 12},
)

# 5. 14-3_beatsync_drift.png
deck.bullets_slide(
    "14-3_beatsync_drift.png",
    "なぜ単純な Time.deltaTime 積算ではズレるのか",
    [
        ("① オーディオクロック vs CPU フレーム時間の微小誤差", "再生デバイスのクロックとフレーム積算時間は長時間で必ず乖離する"),
        ("② ポーズ・ヒッチ・フレームドロップの影響", "ロードやスパイクのたびに単純加算タイマーは楽曲からズレていく"),
        ("③ CRIWARE BeatSync (Synced) イベントの役割", "楽曲データ側の正確な拍イベントと _musicPlayer.Time を基準に同期を取る"),
    ],
)

# 6. 14-4_soft_correction.png
deck.compare_slide(
    "14-4_soft_correction.png",
    "拍回数・前回拍差・累積理論時刻 と ソフト補正",
    {
        "title": "NG: 拍ごとにハードリセット",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "BeatSync 到達のたびに時刻を強制上書き",
            "リズムガイドバーのノーツが急にワープする",
            "判定ウィンドウが一瞬飛びプレイヤーに違和感",
        ],
    },
    {
        "title": "OK: 3 指標監視 + ソフト補正",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "「拍回数」「前回拍との時間差」「累積理論時刻」を監視",
            "理論時刻と実測時刻の微小ズレを滑らかに吸収",
            "ノーツの滑らかさと長時間プレイの精度を両立",
        ],
    },
)

# 7. 14-5_rhythm_spec_overview.png
deck.bullets_slide(
    "14-5_rhythm_spec_overview.png",
    "リズム判定の基本仕様（BPM 84 共通）",
    [
        ("① 対象アクション", "攻撃アクションのみがリズム判定対象（回避アクションは対象外）"),
        ("② BPM 84 固定", "全ステージ BPM 84（4 拍子 1 拍 ≒ 0.714 秒、1 小節 4 拍 ≒ 2.857 秒）"),
        ("③ 初回入力", "コンボ初回入力は「1 拍子・Just なし」として扱い基準点を開始する"),
        ("④ タイムアウト", "2 小節（約 5.714 秒）未入力、または被弾 HP 減少時にリズム状態をリセット"),
    ],
)

# 8. 14-6_beat_table.png
deck.table_slide(
    "14-6_beat_table.png",
    "6 拍子種と 1 小節比テーブル（RhythmJudgmentDefinitionAsset）",
    ["拍子", "1 小節比の範囲", "備考・優先ルール"],
    [
        ["8 拍子", "0.0000 〜 0.1480", "最短拍子（重なり時は短い拍子優先）"],
        ["6 拍子", "0.1458 〜 0.2083", "8 拍子との重なり区間は 8 拍子・Just 範囲優先"],
        ["4 拍子", "0.2083 〜 0.3000", "基本の 1 拍（約 0.714 秒）"],
        ["3 拍子", "0.3000 〜 0.4167", "3 連符系リズム"],
        ["2 拍子", "0.4167 〜 0.7500", "2 分音符間隔"],
        ["1 拍子", "0.7500 以上", "全音符間隔・コンボ初回入力"],
    ],
    col_ratios=[0.18, 0.30, 0.52],
    note=("数値の正本", "コードへハードコードせず必ず RhythmJudgmentDefinitionAsset.asset を参照する"),
)

# 9. 14-7_quantize_logic.png
deck.compare_slide(
    "14-7_quantize_logic.png",
    "入力連携 と クオンタイズ基準点の仕組み",
    {
        "title": "今回の判定：実際の押下時刻を使用",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "プレイヤーが押した実時刻と前回基準点の差を計算",
            "1 小節比に換算し 6 拍子テーブルで拍子と Just を判定",
            "手触りの素直さをそのまま評価に反映する",
        ],
    },
    {
        "title": "次回基準点：8 等分 / 6 等分へクオンタイズ",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "次回の開始基準点はそのまま使わず誤差累積を防止",
            "1 小節の 8 等分 / 6 等分グリッドの最寄り点へ吸着",
            "8 等分と 6 等分で同距離の場合は 8 等分を優先",
        ],
    },
)

# 10. 14-8_equipment_bgm_rule.png
deck.table_slide(
    "14-8_equipment_bgm_rule.png",
    "装備 BGM 切り替えシステム（CRI セレクター）",
    ["スキル装備数", "フレーズ循環シーケンス", "切替単位・セレクター"],
    [
        ["2 スキル装備", "[原曲, S1, 原曲, S2]", "Selector_BGM / S00 等を既定 4 小節区切りで切替"],
        ["3 スキル装備", "[原曲, S1, S2, S3]", "小節切り替わり同期でフレーズラベル予約更新"],
    ],
    col_ratios=[0.18, 0.30, 0.52],
)

# 11. 14-9_equipment_bgm_layers.png
deck.table_slide(
    "14-9_equipment_bgm_layers.png",
    "装備 BGM 切り替えのクリーンアーキテクチャ構成",
    ["レイヤー", "主要クラス・アセット", "役割"],
    [
        ["Domain / App", "BgmSelectorSequence / EquipmentBgmService", "フレーズ循環順の決定と進行管理"],
        ["Adaptor", "EquipmentBgmController", "CurrentBeatRx を購読し切替通知"],
        ["Persistent", "IBgmSelectorPlayer -> MusicPlayer", "SetSelectorLabel で CRI セレクター操作"],
        ["Infra / Comp", "LabelTableAsset / EquipmentBgmInitializer", "Order 250 初期化（MusicSync 200 の後）"],
    ],
    col_ratios=[0.18, 0.44, 0.38],
)

# 12. 14-10_boundary_separation.png
deck.compare_slide(
    "14-10_boundary_separation.png",
    "2026-12-08 確定 (D01)：Battle ⇄ Music 境界分離",
    {
        "title": "Before（相互直接参照・循環 5 サイクル）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "AttackDefinition と RhythmInputRecord が相互参照",
            "Battle と Music の間で 5 つの循環依存が発生",
            "片方の変更がもう片方を連鎖的に破壊する状態",
        ],
    },
    {
        "title": "After（Music 完全独立・循環 0）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "Music モジュールから Battle 型への参照を完全撤廃",
            "出力ポートの抽象化＋Adaptor 層での変換に集約",
            "循環依存ゼロを達成し単独テスト・改修が可能に",
        ],
    },
)

# 13. 14-11_pitfalls.png
deck.bullets_slide(
    "14-11_pitfalls.png",
    "実務での注意点・デバッグ観点",
    [
        ("① MusicSyncView の実行順 -900 を崩さない", "他の戦闘・UI の Update より先に拍と時刻を必ず確定させる"),
        ("② 正本は RhythmJudgmentDefinitionAsset", "拍子比率や Just 幅のマジックナンバーをコードへ直書きしない"),
        ("③ Time.deltaTime を使わない", "必ずオーディオ再生時刻と Time.unscaledDeltaTime を基準にする"),
        ("④ Music から Battle の型を絶対に using しない", "D01 境界分離を厳守し、連携は出力ポートと Adaptor で行う"),
    ],
)

# 14. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：音楽同期・リズム判定の 4 本柱",
    [
        ("① Order 200 & ExecutionOrder(-900)", "オーディオ時刻駆動で毎フレーム最初に拍を更新"),
        ("② 累積理論時刻とソフト補正", "拍回数・前回拍差を監視しワープさせずズレを吸収"),
        ("③ BPM 84・6 拍子・8/6 等分クオンタイズ", "実押下で判定し、次回基準点だけグリッド吸着"),
        ("④ Order 250 装備 BGM & 境界分離", "CRI セレクター切替と Battle ⇄ Music 循環ゼロを徹底"),
    ],
)

deck.credit_slide()
deck.verify_all()
