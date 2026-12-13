"""PRG-03 第3章 なぜ設計を分けるのか 動画素材（assets/ のスライド画像）を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "第3章 なぜ設計を分けるのか", accent=ACC, strict=True)

# 1. slide_01_title.png
deck.title_slide(
    "slide_01_title.png",
    "第3章 なぜ設計を分けるのか",
    "3つの基底概念・5つの破綻・6レイヤー全体マップ・設計原則",
)

# 2. slide_02_three_pillars.png
c = deck.new_slide("設計思想の3つの基底概念（PD正本 / DesignPhilosophy.md）", "slide_02_three_pillars.png")
pillars = [
    ("① 拡張性", ACC, (235, 242, 252),
     "既存の安定したコードを壊さずに、新しい武器・スキル・ギミック・判定ルールを後から安全に追加できること。"),
    ("② 変更柔軟性", COLORS["OK"], (235, 246, 240),
     "ゲームバランス調整や UI 仕様変更が入ったとき、修正範囲を 1〜数クラスに局所化し他への波及を防ぐこと。"),
    ("③ 大人数開発", COLORS["PU"], (253, 240, 232),
     "計算ロジック担当・UI 表示担当・セーブ担当が並行作業しても、同じファイルを奪い合わず衝突しないこと。"),
]
for idx, (title, col, bg, desc) in enumerate(pillars):
    x = 80 + idx * 600
    c.box((x, 175, x + 560, 775), radius=18, fill=bg, outline=col, width=4)
    c.ctext(x + 280, 220, title, size=40, fill=col)
    c.wrapped_text(x + 36, 325, desc, size=29, fill=COLORS["INK"], max_w=488, line_spacing=1.55, safe_y=755)
deck.save(c, "slide_02_three_pillars.png")

# 3. slide_03_bad_example.png
deck.code_slide(
    "slide_03_bad_example.png",
    "悪い例：TrainingComboManager（1クラスに全部詰め込み）",
    [
        "public sealed class TrainingComboManager : MonoBehaviour",
        "{",
        "    public void OnNoteHit(bool isPerfect)",
        "    {",
        "        // ① ルール計算（コンボ・スコア倍率）",
        "        _combo++;",
        "        _score += isPerfect ? 300 : 100;",
        "        // ② UI 表示更新（UGUI へ直結合）",
        "        _comboText.text = $\"{_combo} COMBO\";",
        "        // ③ サウンド再生（演出へ直結合）",
        "        _audioSource.PlayOneShot(_hitSe);",
        "        // ④ ファイル保存（I/O・保存形式へ直結合）",
        "        File.WriteAllText(_savePath, _score.ToString());",
        "    }",
        "}",
    ],
    notes=[
        ("① ルール計算", "Domain が持つべき純粋な加算・倍率", ACC),
        ("② UI / ③ サウンド", "View の描画と Audio に強結合", COLORS["NG"]),
        ("④ ファイル I/O", "Infra の保存方式まで 1 メソッドに混在", COLORS["PU"]),
    ],
    hl={5, 6, 8, 10, 12},
)

# 4. slide_04_five_failures.png
deck.bullets_slide(
    "slide_04_five_failures.png",
    "単一クラス肥大化で起きる「5つの破綻パターン」",
    [
        ("① 肥大化（God Object 化）", "演出やランキングが足され数千行になり、誰も読めない・直せない状態になる"),
        ("② コンフリクト多発", "複数メンバーが同じ巨大スクリプトを同時に編集し、Git の競合が毎回発生する"),
        ("③ 仕様変更の連鎖爆発", "Text を TextMeshPro に変えただけで計算やセーブと同じファイルが壊れる"),
        ("④ テスト不能", "10コンボの倍率だけ検証したいのに、音再生やファイル書き出しが動いてしまう"),
        ("⑤ 再利用不能", "チュートリアルでセーブなしにコンボ計算だけ使いたくても分離できない"),
    ],
    footer="1 クラスに複数の責務を混ぜるほど開発速度が急低下する",
)

# 5. slide_05_six_layers_map.png
deck.table_slide(
    "slide_05_six_layers_map.png",
    "6レイヤー全体マップ（＋ 0.Utility）",
    ["レイヤー", "役割のイメージ", "Unity 依存", "主な担当内容"],
    [
        ["0.Utility", "共通の道具箱", "一部可", "数学ヘルパー・汎用拡張（ゲーム固有ルール禁止）"],
        ["1.Domain", "純粋なルール計算", "原則なし", "ダメージ・スコア・コンボ計算・Entity・VO"],
        ["2.Application", "処理の手順書", "原則なし", "ユースケース統括・状態遷移手順・IRepository契約"],
        ["3.Adaptor", "通訳・中継窓口", "最小限", "Controller・Presenter・表示用文字列変換"],
        ["4.View", "見た目と入力窓口", "あり", "MonoBehaviour・UI・Audio・Particle演出"],
        ["5.InfraStructure", "外部との出入口", "あり", "セーブ保存・マスターデータ・SDK連携・DB実装"],
        ["6.Composition", "組み立て工場", "あり", "全部品を new して DI 注入・初期化順序を制御"],
    ],
    col_ratios=[0.18, 0.22, 0.14, 0.46],
)

# 6. slide_06_decompose_combo.png
deck.table_slide(
    "slide_06_decompose_combo.png",
    "TrainingComboManager を 6 レイヤーに分解すると？",
    ["混在していた処理", "移動先のレイヤー", "分離後のクラス例"],
    [
        ["コンボ加算・スコア倍率計算", "1.Domain", "TrainingComboCalculator（ピュア C#）"],
        ["命中→計算→最高記録なら保存", "2.Application", "RecordNoteHitUseCase"],
        ["数値→\"10 COMBO\" 文字列変換", "3.Adaptor", "TrainingComboPresenter"],
        ["TextMeshPro 更新・SE 再生", "4.View", "TrainingComboView（MonoBehaviour）"],
        ["File.WriteAllText で永続化", "5.InfraStructure", "FileComboRepository"],
        ["すべてを組み立てて注入", "6.Composition", "TrainingComboEntryPoint"],
    ],
    col_ratios=[0.34, 0.24, 0.42],
    note=("変更柔軟性", "保存先をローカルファイルからクラウドに変えても、5.InfraStructure だけ差し替えれば済む"),
)

# 7. slide_07_future_roadmap.png
c = deck.new_slide("この先の学習ロードマップ（6レイヤーのつながり）", "slide_07_future_roadmap.png")
stages = [
    ("第4〜7章：つなぐ C# の道具", ACC, (235, 242, 252),
     "・第4章: interface / 合成 / DI\n・第5章: 非同期と Awaiter\n・第6章: イベント駆動 (CG-062)\n・第7章: パフォーマンスと NonAlloc"),
    ("第8章：依存方向ルール", COLORS["TEAL"], (235, 246, 250),
     "・クリーンアーキテクチャの原則\n・6レイヤーの許可参照マトリクス\n・.asmdef によるコンパイル時強制\n・DIP（依存性逆転）の 3 ステップ"),
    ("第9〜16章：貫通・実践へ", COLORS["PU"], (253, 240, 232),
     "・第9章: 1機能を全6レイヤー縦貫通\n・第10〜12章: Composition / Infra / SF\n・第13〜15章: 規約・チーム開発・演習\n・第16章: タワーディフェンス開発"),
]
for idx, (title, col, bg, desc) in enumerate(stages):
    x = 80 + idx * 600
    c.box((x, 185, x + 550, 745), radius=18, fill=bg, outline=col, width=4)
    c.ctext(x + 275, 225, title, size=34, fill=col)
    c.wrapped_text(x + 36, 320, desc, size=27, fill=COLORS["INK"], max_w=478, line_spacing=1.6, safe_y=730)
    if idx < 2:
        c.ctext(x + 575, 445, "→", size=42, fill=COLORS["INK"])
deck.save(c, "slide_07_future_roadmap.png")

# 8. slide_08_design_principles.png
c = deck.new_slide("設計原則の入口：知っておきたい 6 つのキーワード", "slide_08_design_principles.png")
kw = [
    ("Clean Architecture", "中心のルール（Domain）を UI や DB など外側の都合から守る"),
    ("DDD（ドメイン駆動設計）", "企画・ゲームの言葉（コンボ・ノーツ等）をそのまま型とメソッドに表現"),
    ("SOLID 原則", "単一責任 SRP・開放閉鎖 OCP・依存逆転 DIP など設計の土台"),
    ("KISS の原則", "複雑な抽象をむやみに作らずシンプルに保つ（過剰設計へのブレーキ）"),
    ("CQS（コマンド・クエリ分離）", "状態を変える処理（Command）と参照するだけの処理（Query）を分ける"),
    ("MVVM", "3.Adaptor の ViewModel と 4.View をデータバインディングで連携"),
]
for idx, (title, desc) in enumerate(kw):
    x = 80 + (idx % 3) * 600
    y = 175 + (idx // 3) * 320
    c.box((x, y, x + 560, y + 290), radius=16, fill=COLORS["CARD"], outline=ACC, width=3)
    c.text((x + 28, y + 24), title, size=30, fill=ACC, max_w=504)
    c.wrapped_text(x + 28, y + 92, desc, size=25, fill=COLORS["INK"], max_w=504, line_spacing=1.45, safe_y=y + 278)
deck.save(c, "slide_08_design_principles.png")

# 9. slide_09_handson.png
deck.table_slide(
    "slide_09_handson.png",
    "ハンズオン演習：仕様変更 3 ケースと 6 レイヤー振り分けワーク",
    ["項目", "内容"],
    [
        ["前提状態", "feature/training/<名前>、第2章完了済み、TrainingSandbox.unity"],
        ["作成ファイル", "Assets/Training/Notes/TrainingWork_Ch03_<自分の名前>.md"],
        ["手順① 機能選定", "好きなゲーム機能を 1 つ選び、機能概要を記述する"],
        ["手順② 変更3ケース", "起こりそうな仕様変更を 3 つ考え、修正すべきレイヤーと理由を書く"],
        ["手順③ 振り返り", "もし 1 つの MonoBehaviour だった場合に起きるトラブルをメモする"],
        ["完了条件", "同じ研修ブランチへ [Ch03] 6レイヤー振り分けワーク としてローカルコミット"],
    ],
    col_ratios=[0.22, 0.78],
)

# 10. slide_10_quiz_summary.png
deck.compare_slide(
    "slide_10_quiz_summary.png",
    "第3章 まとめ と 確認クイズ",
    {
        "title": "第3章のまとめ",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "設計の目的：拡張性・変更柔軟性・大人数開発",
            "1 クラス詰め込みは God Object 化など 5 つの破綻を生む",
            "6 レイヤー ＋ 0.Utility に責務を分けて開発する",
            "合言葉：全体地図を頭に置いて次の C# の道具へ進む",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第3章末の確認クイズ 15 問に挑戦する",
            "6 レイヤーの役割と 6 つの設計原則キーワードを復習",
            "次回 PRG-04: 第4章 設計で使う C# の道具①",
            "抽象化（interface）・継承より合成・DI を詳しく解説！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
