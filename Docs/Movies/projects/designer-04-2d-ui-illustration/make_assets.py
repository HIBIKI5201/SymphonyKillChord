"""DSN-04 デザイナー研修④：2Dイラスト・UIデザイナー向け制作と納品 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["teal"]
deck = SlideDeck(OUT, "DSN-04 2D・UI研修", accent=ACC, strict=True)

deck.title_slide("title.png", "2Dイラスト・UI 制作と納品", "DSN-04 / トンマナ・UIToolkit 連携・発注書と流用（約8分）", series="デザイナー研修④")
deck.bullets_slide("agenda.png", "本日のメニュー", [
    "1. アートディレクションと世界観トンマナ",
    "2. 2D イラストの Drive 分類・命名・納品ルール",
    "3. UI 技術分担（UI Toolkit vs UGUI）と構築 7 ステップ",
    "4. 発注書とマスターアセットリストの確認・流用ルール",
])
deck.bullets_slide("art_direction.png", "SKC のアートディレクションと世界観", [
    ("コンセプト", "アニメ調キャラ × リアル戦場 × サイバーパンクネオン＆音楽 VFX"),
    ("キーワード", "電脳サイケデリック / かっこいい / 見て楽しい / インパクト大"),
    ("参考タイトル", "Cyberpunk 2077 / ペルソナ5 / DMC5 / Hi-Fi Rush / 学マス 等"),
])
deck.code_slide("illust_drive_folders.png", "2D イラスト Drive 構成と命名実例", [
    "03_Art/2D/",
    "├── Character/  (CHS_Symphony, CHS_Prelude, CHS_Triad)",
    "├── Background/ (ENV_BG_Home)",
    "├── UI/         (UI_SkillIcon_01, UI_Button_off)",
    "├── Emblem/     (EMB_ZeroDivide)",
    "├── KeyVisual/  /",
    "└── Other/      (三面図・資料 REF_*)",
    "// Source: .psd / .clip   Export: .png （両方納品）",
], notes=[
    ("形式必須", "元データ .psd/.clip と書出 .png を両方提出"),
], hl={7})
deck.compare_slide("illust_ok_ng.png", "2D・UI アセット OK / NG 例",
    {"title": "NG（タイポ・日付・空フォルダ）", "color": COLORS["NG"], "bg": (253, 240, 232), "lines": [
        "UI_Skll〇_月.日付.png", "Symphony_tachie_v2.png", "フォルダ作成のみで中身が空",
    ]},
    {"title": "OK（正しい命名・カテゴリ分類）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "UI_SkillIcon_01.png", "CHS_Symphony.png（旧版は Archive）", "Source と Export 両方に最新配置",
    ]})
deck.compare_slide("ui_tech_split.png", "Unity UI の技術分担：UI Toolkit vs UGUI",
    {"title": "UI Toolkit（OutGame 担当）", "color": ACC, "bg": (235, 245, 248), "lines": [
        "タイトル/ホーム/作戦/研究/改造/設定", "UXML・USS・C# 分離でレスポンシブ", "全画面パッド対応（選択1.1倍/押下0.9倍）",
    ]},
    {"title": "UGUI（InGame 担当）", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "戦闘 HUD・ロード・ポーズ画面", "Canvas ＋ TextMeshPro", "頻繁な生成破棄・移動フェードに有利",
    ]})
deck.bullets_slide("ui_7steps_flow.png", "UI 構築 7 ステップ（PL・DSN・PG 連携）", [
    ("①〜③ 骨格", "仕様大枠(PL) → ワイヤーフレーム(DSN/PL) → UI 仮配置(PG)"),
    ("④〜⑤ 制作", "トンマナ決定(DSN) → 03_Art/2D/UI/ へ .png 納品(DSN)"),
    ("⑥〜⑦ 仕上げ", "最終配置(PG) → 全員で試遊・修正"),
])
deck.table_slide("ui_button_terms.png", "PG と噛み合う「ボタン実装 3 用語」", ["用語", "内容・実装先"], [
    ["①見た目", "静的画像・色・サイズ（Button.uss .btn-skin 200×100）"],
    ["②アニメーション", "拡縮パルス（ButtonPulseAnimationManipulator）"],
    ["③全部", "見た目＋アニメ＋クリック/フォーカス一括適用"],
], col_ratios=[0.26, 0.74])
deck.bullets_slide("order_master_list.png", "発注書とマスターアセットリスト確認", [
    ("① 一元管理先", "Notion マスターアセットリスト（107 件以上管理）"),
    ("② 4 確認ポイント", "プロパティ / 機能概要 / UI 詳細(色・解像度) / 使用場所"),
    ("③ ステータス更新", "制作開始時・納品完了時は進行度を必ず更新"),
])
deck.table_slide("order_reuse_example.png", "UI 発注書の読み方と差分流用ルール", ["アイコン (100×100)", "モチーフ / 流用ルール"], [
    ["体力 / 攻撃 / 防御", "ハート / 弾丸＋上矢印 / 盾"],
    ["会心率 / 会心ダメ / 射程", "稲妻＋弾丸 / ＋上矢印 / クロスヘア"],
    ["流用ルール", "ステータスとスキルツリーで共通流用"],
    ["未開放ノード", "南京錠 1 種で統一（グレーアウト差分不要）"],
], col_ratios=[0.36, 0.64])
deck.bullets_slide("summary.png", "2D・UI デザイナー研修 まとめ", [
    "1. 電脳サイケ×リアル戦場×アニメ調のトンマナを共有",
    "2. 03_Art/2D/ の 6 分類と Source(.psd/.clip)/Export(.png) 両方納品",
    "3. OutGame＝UI Toolkit / InGame＝UGUI・パッド 1.1倍/0.9倍",
    "4. UI 構築 7 ステップ・ボタン 3 用語・流用ルールを事前確認",
])
deck.credit_slide("credit.png")
deck.verify_all()
