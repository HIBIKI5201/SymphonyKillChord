"""DSN-02 デザイナー研修②：3Dキャラ・背景モデラー向けUnity連携と納品 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["purple"]
deck = SlideDeck(OUT, "DSN-02 3Dモデラー研修", accent=ACC, strict=True)

deck.title_slide("title.png", "3Dキャラ・背景 Unity 連携", "DSN-02 / SpringBone・SilToon・環境/武器納品（約12分）", series="デザイナー研修②")
deck.bullets_slide("agenda.png", "本日のメニュー", [
    "1. モデラー向け Unity セットアップ追加手順",
    "2. キャラ・武器モデル納品と SpringBone 仕様",
    "3. リアルトゥーンシェーダー「SilToon」設定と輪郭線",
    "4. 背景・乗り物モデル納品と OK / NG 命名例",
])
deck.bullets_slide("unity_setup_modeler.png", "モデラー向け Unity 環境・Git チェック", [
    ("① Unity バージョン", "6000.3.10f1 ＋ Android Build Support が必須"),
    ("② クローン先パス", "半角英数字のみ（SymphonyKillChord）"),
    ("③ 初回セットアップ", "Setup.bat / Setup.command 実行（Library 構築中は待機の事）"),
    ("④ 作業ブランチ", "feature/[段階]/[名前]/designer（同期元・PR先は master）"),
])
deck.code_slide("unity_workspace_paths.png", "Unity プロジェクト内のモデラー配置先", [
    "// 確認用・個人作業シーン",
    "Assets/Level/Scenes/Develop/Designer/<担当者>/",
    "",
    "// モデル・テクスチャ・マテリアル取込先",
    "Assets/Arts/Models/<アセット名>/",
    "",
    "// 注意: テスト用ファイルで Assets/Arts/Models/ を汚さない",
    "// 新規追加時は .meta ファイルも必ずペアでコミット！",
], notes=[
    ("整理原則", "本番モデル領域と確認シーンを明確に分離"),
], hl={1, 4})
deck.table_slide("char_delivery_targets.png", "キャラ・武器モデルの納品対象と命名規則", ["分類", "命名例（接頭辞）"], [
    ["主人公 / ボス", "CHM_Symphony / CHM_Soldier14"],
    ["1 / 2 / 3 拍子武器", "WPN_AntiMaterielRifle / LeverActionRifle / Revolver"],
    ["4 / 6 / 8 拍子武器", "WPN_Handgun / AssaultRifle / SMG"],
], col_ratios=[0.28, 0.72], note=("商標注意", "武器は実銃の商標を避けた架空銃デザインにする"))
deck.code_slide("char_drive_fbx.png", "キャラ・武器の Drive 構成と書き出し注意点", [
    "03_Art/3D/Character/CHM_Symphony/{Source, Export}",
    "03_Art/3D/Weapon/WPN_Revolver/{Source, Export}",
    "// Export/ 内: Model/*.fbx  Texture/*.png",
    "",
    "// Maya / mGear 書き出し 3 点:",
    "// 1. Namespace を削除・統合",
    "// 2. コントロールリグ除外・ジョイントのみベイク",
    "// 3. Humanoid 階層 rig -> jnt_org -> root_C0_root_Jnt 維持",
], notes=[
    ("日付禁止", "旧 モデル名_[日付] 規則は廃止"),
], hl={0, 1, 7})
deck.bullets_slide("springbone_overview.png", "揺れもの仕様：SpringBone ハイブリッド方針", [
    ("パッケージ", "com.unity.springbone（Release 1.2 必須、1.1 は警告大量）"),
    ("ボーン可視化", "AnimationRigging > BoneRendererSetup を利用"),
    ("役割分担", "髪などチェーン部位＝SpringBone ／ 布部位＝Magica Cloth 2"),
    ("厳禁事項", "同一ボーンを SpringBone と Magica Cloth 両方で駆動しない"),
])
deck.bullets_slide("springbone_setup_steps.png", "SpringBone 基本セットアップ 4 ステップ", [
    ("① ウィンドウを開く", "Window > Animation > SpringBone > SpringBone"),
    ("② Create or Update Manager", "床コライダー生成（床より下にボーンが来るとバグ）"),
    ("③ Add SpringBone", "揺らしたいボーンを選択して登録"),
    ("④ Create Origin", "末端ボーン先端に空の子オブジェクトを自動追加"),
])
deck.table_slide("springbone_params_csv.png", "SpringBone 4 大パラメータと CSV 引継ぎ", ["項目", "内容・注意点"], [
    ["4 大パラメータ", "力（硬さ/抵抗/重力/風）・角度制限・距離制限・当り判定"],
    ["ボーン名紐づけ", "更新時のボーン改名は厳禁！"],
    ["CSV 保存 / 復元", "Save to CSV → SpringBoneWindow > Dynamics CSV > Load"],
], col_ratios=[0.28, 0.72])
deck.bullets_slide("siltoon_overview.png", "専用リアルトゥーンシェーダー「SilToon」", [
    ("目指すルック", "ドールズフロントライン 2・エンドフィールド風"),
    ("Base シェーダー", "Custom/SilToon/Base（体・髪・肌・瞳）"),
    ("FaceOverlay", "Custom/SilToon/FaceOverlay（半透明の目・眉）"),
    ("参考マテリアル", "Assets/DevelopProducts/Research/ToonShader/Materials/..."),
])
deck.table_slide("siltoon_4passes.png", "SilToon 4 パス構造とステンシル", ["パス / 機能", "役割"], [
    ["MAIN", "3 段階トゥーン ＋ リム / PBR / SSS"],
    ["OUTLINE", "背面押し出し（Cull Front）"],
    ["FAKE_SHADOW", "前髪の影を顔へ投影（URP RenderObjects）"],
    ["ShadowCaster", "ルートに SilToonShadowCaster 付与"],
], col_ratios=[0.28, 0.72])
deck.code_slide("siltoon_outline_bake.png", "輪郭線割れ対策：スムーズ法線ベイク", [
    "// 手順:",
    "// 1. Tools/MeshAssetTool/①Generate Mesh Assets",
    "// 2. Tools/MeshAssetTool/②Apply Mesh Assets",
    "//    (または Inspector の BakeSmoothNormals)",
    "// 3. マテリアルで _IsSmoothNormal を ON",
    "",
    "// 主な調整パラメータ:",
    "_OutlineWidthLit     // 明部の輪郭線太さ",
    "_OutlineWidthShadow  // 暗部の輪郭線太さ",
    "_ZOffset             // 顔の余計な線を抑制",
], notes=[
    ("保存先", "平均化法線は UV4 (TEXCOORD3) に格納"),
], hl={4, 7, 8, 9})
deck.code_slide("env_delivery_rules.png", "背景・乗り物モデルの Drive 納品構成", [
    "03_Art/3D/Environment/ENV_Building_06/{Source, Export}",
    "03_Art/3D/Vehicle/VEH_MilitaryTruck/{Source, Export}",
    "",
    "// 実在アセット例:",
    "// 建物: ENV_BG_Home / ENV_Building / ENV_Prop_Sandbag",
    "// 乗り物: VEH_Bus / VEH_MilitaryTruck / VEH_Helicopter",
    "// 形式: Source(.blend/.mb/.spp) Export(.fbx/.unitypackage)",
], notes=[
    ("接頭辞注意", "乗り物は ENV_ ではなく VEH_ を使う"),
], hl={0, 1})
deck.compare_slide("env_ok_ng.png", "背景・乗り物モデラーの OK / NG 例",
    {"title": "NG（接頭辞抜け・空白・片方のみ）", "color": COLORS["NG"], "bg": (253, 240, 232), "lines": [
        "building_06 1.prefab", "Bus_0815.fbx", "tex1.png（親アセット不明）", "Export のみ提出",
    ]},
    {"title": "OK（正しい命名・両方納品）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "ENV_Building_06.prefab", "VEH_Bus.fbx", "ENV_Building_06_BaseColor.png", "Source と Export 両方納品",
    ]})
deck.bullets_slide("summary.png", "3D モデラー研修 まとめチェックリスト", [
    "1. 作業は Develop/Designer/、モデルは Assets/Arts/Models/＋.meta",
    "2. Maya Namespace 削除＆Humanoid 階層維持・ボーン改名厳禁",
    "3. SpringBone は Release 1.2 ＋ CSV 引継ぎ（床下配置 NG）",
    "4. SilToon 法線ベイク ON ／ 背景 ENV_・乗り物 VEH_ で両方納品",
])
deck.credit_slide("credit.png")
deck.verify_all()
