"""PRG-08 第8章 クリーンアーキテクチャと6レイヤー 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "第8章 クリーンアーキテクチャと6レイヤー", accent=ACC, strict=True)

# 1. 01_title.png
deck.title_slide(
    "01_title.png",
    "第8章 クリーンアーキテクチャと6レイヤー",
    "依存ルール・CG-040 名前空間・asmdef 強制・DIP の 3 ステップ",
)

# 2. 02_why_6layers.png
deck.compare_slide(
    "02_why_6layers.png",
    "なぜ 6 レイヤーに分けるのか",
    {
        "title": "「何でも MonoBehaviour」の 3 大破綻",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "変更波及：UI を少し直しただけで計算やセーブが壊れる",
            "テスト不能：シーンを再生して敵を倒さないと検証できない",
            "衝突多発：複数人が同じ巨大スクリプトを編集してコンフリクト",
        ],
    },
    {
        "title": "クリーンアーキテクチャによる解決",
        "color": ACC,
        "bg": (235, 246, 250),
        "lines": [
            "ゲームルール（1.Domain）を Unity・UI・保存方式から独立",
            "0.Utility ＋ 6 レイヤーで責務ごとに居場所を明確化",
            "依存方向をルール化し長期開発でも破綻しない土台を維持",
        ],
    },
)

# 3. 03_folder_and_scope.png
c = deck.new_slide("フォルダ構成とライフサイクル区分", "03_folder_and_scope.png")
c.code(80, 155, 760, [
    "KillChordUnity/Assets/Scripts/",
    "├── 0.Utility/",
    "├── 1.Domain/",
    "├── 2.Application/",
    "│   ├── InGame/Score/",
    "│   ├── OutGame/Title/",
    "│   └── Persistent/Save/",
    "├── 3.Adaptor/",
    "├── 4.View/",
    "├── 5.InfraStructure/",
    "└── 6.Composition/",
], size=27)

scopes = [
    ("InGame", "バトル・リズムプレイ中のみ生存する機能（コンボ・判定・敵管理）", ACC),
    ("OutGame", "タイトル・選曲・リザルト等のメニュー画面で生存する機能", COLORS["TEAL"]),
    ("Persistent", "アプリ起動〜終了までシーンを跨いで永続生存（セーブ・音響基盤）", COLORS["PURPLE"]),
]
c.text((890, 155), "ライフサイクル 3 区分（<Scope>）", size=34, fill=COLORS["INK"])
for i, (sc_title, sc_desc, col) in enumerate(scopes):
    y = 225 + i * 200
    c.box((890, y, 1840, y + 175), radius=16, fill=COLORS["CARD"], outline=col, width=3)
    c.text((920, y + 20), sc_title, size=34, fill=col)
    c.wrapped_text(920, y + 76, sc_desc, size=26, fill=COLORS["INK"], max_w=890, line_spacing=1.4, safe_y=y + 168)
deck.save(c, "03_folder_and_scope.png")

# 4. 04_namespace_cg040.png
c = deck.new_slide("名前空間ルール（CG-040）", "04_namespace_cg040.png")
c.box((80, 160, 1840, 480), radius=18, fill=(235, 242, 252), outline=COLORS["MB"], width=4)
c.text((120, 190), "本番コード規則（フォルダ構成と 1 対 1 対応 / 先頭番号 1. 等は不要）", size=32, fill=COLORS["MB"])
c.ctext(960, 260, "KillChord.<Layer>.<Scope>.<Feature>", size=46, fill=COLORS["INK"])
c.text((140, 355), "例：KillChord.Domain.InGame.Battle   /   KillChord.Application.InGame.Score", size=28, fill=COLORS["OK"])
c.text((140, 408), "　　KillChord.InfraStructure.Persistent.Save   /   KillChord.View.OutGame.Title", size=28, fill=COLORS["OK"])

c.box((80, 520, 1840, 815), radius=18, fill=(253, 240, 232), outline=ACC, width=4)
c.text((120, 550), "研修専用サンプル（第8章以降：Assets/Training/Scripts/Sample/ 配下）", size=32, fill=ACC)
c.ctext(960, 625, "KillChord.Training.Sample.<Layer>", size=44, fill=COLORS["INK"])
c.ctext(960, 715, "例：KillChord.Training.Sample.Domain   /   KillChord.Training.Sample.Application", size=28, fill=COLORS["INK"])
deck.save(c, "04_namespace_cg040.png")

# 5. 05_dependency_matrix.png
deck.table_slide(
    "05_dependency_matrix.png",
    "6レイヤー間の参照方向表（外側から内側への一方向依存）",
    ["参照元レイヤー", "参照を許可する先", "UnityEngine 参照"],
    [
        ["0.Utility", "なし（最下層の汎用道具のみ）", "最小限（汎用のみ）"],
        ["1.Domain", "0.Utility", "原則禁止（純粋 C#）"],
        ["2.Application", "0.Utility / 1.Domain", "原則禁止（純粋 C#）"],
        ["3.Adaptor", "0.Utility / 1.Domain / 2.Application / 他Adaptor", "最小限（UI非依存）"],
        ["4.View", "0.Utility / 3.Adaptor（IViewModel 等）", "許可（MonoBehaviour）"],
        ["5.InfraStructure", "0.Utility / 1.Domain / 2.Application", "許可（SO・SDK）"],
        ["6.Composition", "0〜5 の全レイヤー（唯一の特権）", "許可（DI・初期化）"],
    ],
    col_ratios=[0.22, 0.54, 0.24],
)

# 6. 06_asmdef_enforcement.png
c = deck.new_slide(".asmdef（Assembly Definition）によるコンパイル時強制", "06_asmdef_enforcement.png")
layers_diag = [
    ("6.Composition", 160, COLORS["PURPLE"]),
    ("4.View  /  5.InfraStructure", 275, COLORS["TEAL"]),
    ("3.Adaptor", 390, ACC),
    ("2.Application", 505, COLORS["MB"]),
    ("1.Domain", 620, COLORS["OK"]),
    ("0.Utility", 735, COLORS["MUTE"]),
]
for label, y, col in layers_diag:
    c.box((100, y, 860, y + 78), radius=14, fill=COLORS["CARD"], outline=col, width=3)
    c.ctext(480, y + 20, label, size=30, fill=col)

c.box((940, 165, 1840, 810), radius=18, fill=(248, 215, 215), outline=COLORS["NG"], width=4)
c.text((980, 205), "参照エラーが出たときの禁止事項！", size=38, fill=COLORS["NG"])
c.wrapped_text(
    980, 285,
    "「コンパイルエラーが出たから .asmdef の Assembly Definition References に上位レイヤーを勝手に足す」は絶対厳禁！\n\n参照できないのは「設計上そこに依存してはいけない」というコンパイル時ガードが正しく働いたサイン。\n\n→ 次の「interface ＋ DI の 3 ステップ（DIP）」で解決する。",
    size=29, fill=COLORS["INK"], max_w=820, line_spacing=1.45, safe_y=795,
)
deck.save(c, "06_asmdef_enforcement.png")

# 7. 07_dip_3steps.png
c = deck.new_slide("interface ＋ DI による逆向き呼び出し（DIP）の 3 ステップ", "07_dip_3steps.png")
steps = [
    ("Step 1：契約を内側に置く", "2.Application / 3.Adaptor に interface（例：ITrainingScoreRepository）を定義する。", COLORS["MB"]),
    ("Step 2：外側が実装する", "5.InfraStructure / 4.View がその interface を実装する（外→内なのでルール合致）。", COLORS["OK"]),
    ("Step 3：Composition が注入", "6.Composition が具象インスタンスを new してコンストラクタ注入（DI）する。", COLORS["PURPLE"]),
]
for idx, (st_h, st_b, col) in enumerate(steps):
    x = 80 + idx * 600
    c.box((x, 160, x + 560, 430), radius=16, fill=COLORS["CARD"], outline=col, width=4)
    c.text((x + 28, 188), st_h, size=30, fill=col, max_w=504)
    c.wrapped_text(x + 28, 252, st_b, size=25, fill=COLORS["INK"], max_w=504, line_spacing=1.45, safe_y=418)
    if idx < 2:
        c.ctext(x + 580, 275, "→", size=34, fill=COLORS["INK"])

c.code(80, 465, 1760, [
    "// Step 1 (2.Application): public interface ITrainingScoreRepository { void SaveBest(int score); }",
    "// Step 2 (5.InfraStructure): public sealed class FileTrainingScoreRepository : ITrainingScoreRepository { ... }",
    "// Step 3 (6.Composition): var useCase = new RecordScoreUseCase(new FileTrainingScoreRepository());",
], size=26, hl={0, 1, 2})
deck.save(c, "07_dip_3steps.png")

# 8. 08_module_and_roles.png
deck.table_slide(
    "08_module_and_roles.png",
    "モジュール間ルール ＆ 各層の代表クラス役割一覧",
    ["レイヤー", "代表クラス・役割（DesignClassRoles）"],
    [
        ["1.Domain", "Entity / ValueObject(VO) / static Calculator（状態を持たない純粋計算）"],
        ["2.Application", "UseCase（手順統括）/ Factory / IRepository（永続化契約）"],
        ["3.Adaptor", "Controller(CG-041: 委譲に徹する) / Presenter / DTO / IViewModel"],
        ["4.View", "ViewModel / View(MonoBehaviour) / Signal / Spawner / Config"],
        ["5.InfraStructure", "Asset(ScriptableObject) / Repository 実装"],
        ["6.Composition", "Initializer / Container（具象生成・DI 注入・初期化順序制御）"],
    ],
    col_ratios=[0.24, 0.76],
    note=("モジュール間ルール", "他モジュール（Battle ↔ Score 等）への依存が許可されるのは 3.Adaptor 層のみ（循環参照防止）"),
)

# 9. 09_exercise_guide.png
deck.table_slide(
    "09_exercise_guide.png",
    "実践演習：クラス配置振り分け演習（全10問）",
    ["項目", "内容"],
    [
        ["前提ブランチ", "feature/training/<自分の名前> を継続使用"],
        ["シーン・確認先", "TrainingSandbox.unity を開き、Scripts/Sample/ の各 .asmdef を確認"],
        ["演習① 振り分け", "ScorePoint 〜 TrainingSampleInitializer の 10 クラスの仕様を読む"],
        ["演習② 回答記入", "配置すべきレイヤー名と CG-040 準拠 KillChord.Training.Sample.<Layer> を記入"],
        ["演習③ 理由記述", "No.9・No.10 についてはその配置にした判断理由も 1 行ずつ記入する"],
        ["完了条件", "解答シートの記入を終え、自分の研修用ブランチへローカルコミットする"],
    ],
    col_ratios=[0.22, 0.78],
)

# 10. 10_summary_quiz.png
deck.compare_slide(
    "10_summary_quiz.png",
    "第8章 まとめ と 確認クイズ",
    {
        "title": "第8章のまとめ",
        "color": ACC,
        "bg": (253, 240, 232),
        "lines": [
            "名前空間は CG-040 でフォルダと 1 対 1（数字接頭辞なし）",
            "依存方向は .asmdef で機械強制（勝手に参照を足さない）",
            "逆向き呼び出しは interface ＋ DI の DIP 3 ステップ",
            "他モジュール連携は 3.Adaptor 層のみ・Controller は CG-041",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["MB"],
        "bg": (235, 242, 252),
        "lines": [
            "PD（Notion）第8章末の確認クイズ 15 問に挑戦する",
            "7×7 の参照方向表と代表クラス役割を整理する",
            "次回 PRG-09: 第9章 1つの機能を縦に追う（全6レイヤー貫通）",
            "入力→Domain→UI反映までの全経路をコードで完全追跡！",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
