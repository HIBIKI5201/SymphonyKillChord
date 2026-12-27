"""PLN-03 プランナー研修③：タスク管理・スプリント運用・マネジメント 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["teal"]
deck = SlideDeck(OUT, "PLN-03 プランナー研修③", accent=ACC, strict=True)

deck.title_slide("title.png", "タスク管理・スプリント運用", "PLN-03 / 1週間サイクル・納期遅れ対応・リード責務（約8分）", series="プランナー研修③")
deck.bullets_slide("01_agenda.png", "本動画のゴールと 4 章構成", [
    "1. スプリント 1 週間サイクル（月更新・土レビュー・日プランニング）",
    "2. タスクの追加・更新・納期前日提出ルール",
    "3. 納期遅れタスクの検知とリスケ対応",
    "4. マネジメントプランナー・リードプランナーの責務",
])
deck.table_slide("02_sprint_cycle.png", "スプリント 1 週間サイクル", ["曜日・時刻", "イベント / 作業"], [
    ["月曜", "スプリント更新・新週タスク開始"],
    ["火〜金", "日次報告・納期 1 日前提出"],
    ["土曜 23:00", "スプリントレビュー（成果振り返り）"],
    ["日曜 22:00", "スプリントプランニング（翌週計画）"],
], col_ratios=[0.24, 0.76], note=("自動連携", "週 16 時間基準 / SinfoniaOperator が毎日朝 7 時に Discord 通知"))
deck.table_slide("03_task_add_update.png", "タスク追加の必須 5 項目と更新ルール", ["区分", "必須項目"], [
    ["追加①〜③", "納期・依存/親子関係・担当職種と氏名"],
    ["追加④〜⑤", "詳細文章・バックログチェックリスト"],
    ["更新 3 項目", "ステータス・進捗コメント・見込み更新"],
    ["納期ルール", "仕様案は 3 日納期同期 ／ 全タスク 1 日前提出"],
], col_ratios=[0.24, 0.76])
deck.bullets_slide("03-1_notion_task_demo.png", "Notion タスク表の操作フロー", [
    ("① 新規タスク作成", "納期・担当者・依存関係を必ず入力する"),
    ("② 完了条件の記述", "本文にチェックリストを作ってゴールを明確化"),
    ("③ ステータス更新", "未着手 → 進行中 → 完了 までこまめに更新する"),
])
deck.compare_slide("04_good_vs_bad_task.png", "困る起票 vs チームが回る起票",
    {"title": "NG：困るタスク起票", "color": COLORS["NG"], "bg": (253, 240, 232), "lines": [
        "タイトルだけで詳細が空", "納期・依存関係が未設定", "当日ギリギリに提出",
    ]},
    {"title": "OK：良いタスク起票", "color": COLORS["OK"], "bg": (235, 246, 240), "lines": [
        "完了条件チェックリスト付き", "依存先・親子リンクを明記", "納期 1 日前提出を徹底",
    ]})
deck.bullets_slide("05_delay_and_reschedule.png", "納期遅れの検知〜リスケ 3 ステップ", [
    ("① 予兆を早期検知", "日次報告チェックで遅れそうなタスクを発見"),
    ("② 現実的な新納期を再設定", "担当者へ連絡し原因・残工数を確認して調整"),
    ("③ 影響範囲を即共有", "依存・後続タスクの全担当者へすぐ連絡する"),
])
deck.table_slide("06_role_division.png", "マネジメント vs リードの責務分担", ["役職", "主な責務"], [
    ["マネジメント (MP)", "進捗管理・現場窓口・課題共有・日程調整"],
    ["リード (LP)", "仕様査定・日次報告最終確認・会議代表者指名"],
], col_ratios=[0.30, 0.70])
deck.bullets_slide("07_lead_review_flow.png", "リードプランナーの仕様査定と権限分散", [
    ("① 検討中の確認", "差し戻し or 承認コメントを明確に返す"),
    ("② 全承認で採用", "合意が揃ったら結論記述 → 仕様書適用 → 適用済"),
    ("③ 権限分散の理由", "会議参加と仕様書適用を分散しボトルネックを防ぐ"),
])
deck.bullets_slide("summary.png", "本日のまとめ（次は PLN-04 へ）", [
    "1. 月曜更新・土曜 23 時レビュー・日曜 22 時プランニング",
    "2. タスク追加は必須 5 項目、提出は納期 1 日前まで",
    "3. 遅れ検知 → 再設定 → 依存先全員へ即共有",
    "4. マネジメントとリードで責務を分担し円滑に回す",
])
deck.credit_slide("credit.png")
deck.verify_all()
