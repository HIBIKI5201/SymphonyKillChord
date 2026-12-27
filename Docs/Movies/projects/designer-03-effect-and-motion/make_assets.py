"""DSN-03 デザイナー研修③：エフェクト・モーションデザイナー向けアセット改造方式 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["green"]
deck = SlideDeck(OUT, "DSN-03 FX・モーション研修", accent=ACC, strict=True)

deck.title_slide("title.png", "FX・モーション改造方式", "DSN-03 / AssetStoreTools・Humanoid・VFX 納品（約8分）", series="デザイナー研修③")
deck.bullets_slide("agenda.png", "本日のメニュー", [
    "1. エフェクト・モーション担当の Unity セットアップ",
    "2. アセット改造方式と AssetStoreTools 取得手順",
    "3. アニメーション × スキル演出（VFX）連携ポイント",
    "4. 納品形式・命名規則と Drive 提出手順",
])
deck.bullets_slide("unity_setup_fx_mot.png", "FX・モーション担当のセットアップ手順", [
    ("① Unity ＆ パス", "6000.3.10f1 ＋ Android Support ／ 半角パス SymphonyKillChord"),
    ("② Setup.bat 実行", "サブモジュール AssetStoreTools・NotionSpecifications を初期化"),
    ("③ 作業場所", "ブランチ .../designer ／ 検証シーン Develop/Designer/"),
    ("④ 削除厳禁", "Drive 05_Programming/AssetStoreTools は CI が ID 参照中"),
])
deck.compare_slide("asset_mod_philosophy.png", "なぜ「アセット改造方式」なのか？",
    {"title": "フルスクラッチ（NG）", "color": COLORS["NG"], "bg": (253, 240, 232), "lines": [
        "制作・学習コストが膨大", "拍子やスキル数に追いつかない", "品質のバラつきが出やすい",
    ]},
    {"title": "アセット改造方式（SKC 標準）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "ストア/Fab の既存アセットをベース利用", "色調・尺・発光を SKC 風に調整", "高品質とスピード納品を両立",
    ]})
deck.bullets_slide("asset_store_tools_flow.png", "AssetStoreTools からの取得・同期手順", [
    ("① 無料アセット", "PG へ抽出依頼、または Assets/AssetStoreTools/ から参照"),
    ("② 有料アセット", "ディレクターへ部費購入を申請"),
    ("③ 同期ツール", "Tools > SymphonyFramework > ExportAssetStoreToolsFolder"),
])
deck.table_slide("distributed_assets.png", "配布済みアセットパック一覧", ["系統", "主なパック"], [
    ["VFX 系", "52SpecialEffectPack / Free Slash VFX / WarFX"],
    ["VFX 系", "FreeQuickEffectsVol1 / Free Fire VFX URP"],
    ["モーション系", "Human Animations / Rapier_Anim_Set"],
    ["モーション系", "Platform_Animation / MC_Sample 等"],
], col_ratios=[0.24, 0.76])
deck.bullets_slide("sync_anim_vfx.png", "キャラアニメ × スキル演出（VFX）連携", [
    ("① AnimationKey × 拍同期", "発生・ヒットタイミングをビートと一致（例: skill_04）"),
    ("② ネオン＆拍子カラー統一", "世界観と UI カラーに合わせて Tint・発光強度を調整"),
    ("③ Particle System 改造", "Blend Mode・Gravity・Noise・Sub Emitter を活用"),
])
deck.bullets_slide("humanoid_rig_check.png", "モーション書き出し時の Humanoid 注意点", [
    ("① Humanoid Avatar 準拠", "全キャラモーションを Unity Humanoid リグに統一"),
    ("② Maya / Blender 注意点", "Namespace 削除・リグ除外・rig->jnt_org->root 階層維持"),
    ("③ 実キャラで確認", "シンフォニー等で足滑り・ルート移動・ループ繋ぎを検証"),
])
deck.code_slide("delivery_format_drive.png", "納品形式と Drive 提出フォルダ構成", [
    "// モーション (.fbx / Unity Humanoid 準拠)",
    "03_Art/Motion/MOT_<カテゴリ>_<名前>/{Source, Export}",
    "// 例: MOT_Move_Player / MOT_Skill_Rifle / MOT_Attack",
    "",
    "// エフェクト (.unitypackage)",
    "03_Art/VFX/VFX_<名前>/{Source, Export}",
    "// 例: VFX_TitleParticle / VFX_Attack / VFX_Explosion",
], notes=[
    ("形式注意", "ParticleはPrefab、VFX Graphはアセット同梱"),
], hl={1, 5})
deck.compare_slide("fx_mot_ok_ng.png", "FX・モーション OK / NG 命名・納品例",
    {"title": "NG（ローマ字・日付・Source空）", "color": COLORS["NG"], "bg": (253, 240, 232), "lines": [
        "Bakuhatu.prefab / Hidan_Hiban01", "Symphony_Attack_0825.fbx", "unitypackage だけ置き Source 空",
    ]},
    {"title": "OK（接頭辞分離・両方納品）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "VFX_Explosion / VFX_PlayerHit", "MOT_Attack.fbx（日付なし）", "MOT_ / VFX_ / SE_ で衝突回避＋両方納品",
    ]})
deck.bullets_slide("summary.png", "FX・モーション研修 まとめチェックリスト", [
    "1. Setup 実行と ExportAssetStoreToolsFolder の使い方を把握",
    "2. 配布済みパックから改造ベースを素早く選定",
    "3. AnimationKey × 拍同期 × ネオン色調で SKC らしさを表現",
    "4. MOT_(.fbx) / VFX_(.unitypackage) で Source・Export 両方納品",
])
deck.credit_slide("credit.png")
deck.verify_all()
