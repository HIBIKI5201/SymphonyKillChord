"""DSN-01 デザイナー研修①：全体フロー・アセット命名規則とDrive納品ルール 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "DSN-01 デザイナー研修①", accent=ACC, strict=True)

deck.title_slide("title.png", "全体フロー・命名規則・納品", "DSN-01 / 6職種・プレフィックス・Drive 03_Art・Source/Export（約8分）", series="デザイナー研修①")
deck.bullets_slide("agenda.png", "本日のメニュー", [
    "1. デザイナー 6 職種の役割と全体フロー",
    "2. アセット命名規則（基本形・接頭辞・付属ファイル・改名）",
    "3. Google Drive 提出フォルダ（Source / Export 両方納品）",
    "4. 更新連絡フローと完了チェックリスト",
])
deck.table_slide("roles_overview.png", "デザイナー 6 職種の役割と主な納品物", ["職種", "主な納品物・形式"], [
    ["キャラモデラー", "3D キャラ・武器（.fbx / テクスチャ）"],
    ["背景モデラー", "建物・小物・乗り物（.fbx / .unitypackage）"],
    ["UI デザイナー", "OutGame / InGame UI 素材（.png / トンマナ）"],
    ["イラストレーター", "立ち絵・背景・KV・三面図（.png）"],
    ["モーション", "Humanoid アニメ改造（.fbx）"],
    ["エフェクト", "スキル・環境 VFX 改造（.unitypackage）"],
], col_ratios=[0.28, 0.72])
deck.bullets_slide("workflow_overview.png", "発注から Unity 実装までの全体フロー", [
    ("① 発注確認", "Notion「マスターアセットリスト」と発注書を確認"),
    ("② 制作", "Blender / Maya / Substance / CLIP STUDIO / Unity"),
    ("③ Drive 納品", "03_Art 配下に Source と Export の両方を提出"),
    ("④ 連絡・実装", "更新連絡 → Export のみを Unity へ取込（/designer ブランチ）"),
])
deck.code_slide("naming_basic.png", "アセット命名規則の基本形", [
    "<接頭辞>_<カテゴリ>_<名前>[_<番号>]",
    "",
    "// 例:",
    "CHM_Symphony",
    "WPN_Revolver",
    "ENV_Building_06",
    "UI_SkillIcon_01",
    "VFX_Explosion",
    "MOT_Move_Player",
], notes=[
    ("基本 4 原則", "PascalCase・区切りは _ のみ・半角英数字のみ"),
    ("日付・版数禁止", "旧版は名前に付けず 99_Archive/ へ退避", COLORS["NG"]),
], hl={0})
deck.table_slide("naming_prefixes.png", "職種・種別ごとの接頭辞（プレフィックス）", ["接頭辞", "対象", "接頭辞", "対象"], [
    ["CHM_", "3D キャラモデル", "UI_", "UI 部品"],
    ["CHS_", "2D キャラ立ち絵", "VFX_", "エフェクト"],
    ["WPN_", "武器モデル", "MOT_", "モーション"],
    ["ENV_", "背景・環境", "EMB_", "エンブレム"],
    ["VEH_", "乗り物", "REF_", "三面図・資料"],
], col_ratios=[0.16, 0.34, 0.16, 0.34])
deck.compare_slide("naming_ok_ng.png", "実例で学ぶ！アセット命名 NG vs OK",
    {"title": "NG（日付・ローマ字・空白）", "color": COLORS["NG"], "bg": (253, 240, 232), "lines": [
        "Symphony_0304 / _0404_2", "Bakuhatu.prefab / Hidan01", "building_06 1.prefab", "UI_Skll〇_月.日付.png",
    ]},
    {"title": "OK（接頭辞＋PascalCase）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "CHM_Symphony", "VFX_Explosion / VFX_PlayerHit", "ENV_Building_06.prefab", "UI_SkillIcon_01.png",
    ]})
deck.bullets_slide("naming_bg_rename.png", "背景付属ファイル命名と改名厳守ルール", [
    ("付属ファイル", "親アセット名＋役割サフィックス（_BaseColor / _Normal / _Roughness / _Metallic）"),
    ("整理方法", "Export 内に Model/ と Texture/ を分けて整理するのも OK"),
    ("勝手なリネーム禁止", "Unity 取込後の改名は GUID(.meta) やパス参照が壊れる"),
    ("改名時の手順", "必ず事前に PG へ相談し、Unity Editor 上で .meta と一緒に変更"),
])
deck.code_slide("drive_structure.png", "Google Drive『03_Art』提出フォルダ構成", [
    "03_Art/",
    "├── 2D/ (Character, Background, UI, Emblem, KeyVisual, Other)",
    "├── 3D/ (Character, Weapon, Environment, Vehicle)",
    "├── Motion/ (MOT_*)",
    "├── VFX/ (VFX_*)",
    "└── 99_Archive/  // 旧版退避先（削除禁止）",
    "",
    "// 注意: 05_Programming/AssetStoreTools は削除・再作成禁止",
], notes=[
    ("削除禁止", "99_Archive と AssetStoreTools は CI 参照あり", COLORS["NG"]),
], hl={5, 7})
deck.compare_slide("source_export_rule.png", "鉄則：Source と Export の両方納品",
    {"title": "Source/（編集用元データ）", "color": ACC, "bg": (253, 245, 235), "lines": [
        ".mb / .blend / .spp / .psd / .clip", "引き継ぎ・後日の修正に必須", "最新版だけ整理して配置",
    ]},
    {"title": "Export/（Unity 投入データ）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        ".fbx / .png / .prefab / .unitypackage", "Unity へ入れるのは Export のみ", "空でも両方フォルダを用意する",
    ]}, footer="2026 年 12 月監査で 84 フォルダ中 63 件に Source 抜け発覚！")
deck.bullets_slide("update_contact_flow.png", "更新・差し替え時の手順と連絡フロー", [
    ("① 旧版退避", "削除せず 99_Archive/YYYYMMDD_理由/ へ移動"),
    ("② 最新版配置", "同名で Source/・Export/ へ配置"),
    ("③ Notion・Discord 連絡", "アセットリスト更新＋パス・変更点・差替要否を共有"),
    ("④ Unity 取込時", "/designer ブランチで .meta も忘れずコミット"),
])
deck.bullets_slide("checklist.png", "初回納品・研修完了チェックリスト", [
    "1. 自分の職種ページと発注書・マスターアセットリストを確認した",
    "2. 接頭辞＋PascalCase＋日付なしの命名規則を説明できる",
    "3. Drive 03_Art の提出先と Source / Export 構造を確認した",
    "4. 旧版は 99_Archive/ 退避、取込後の改名は事前相談する",
])
deck.credit_slide("credit.png")
deck.verify_all()
