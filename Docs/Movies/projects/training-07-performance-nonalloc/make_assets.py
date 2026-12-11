"""PRG-07 第7章 動画素材（assets/ のスライド画像）を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["teal"]
deck = SlideDeck(OUT, "第7章 NonAlloc", accent=ACC, strict=True)

# 1. 01_title.png
deck.title_slide(
    "01_title.png",
    "第7章 パフォーマンスと NonAlloc",
    "ホットパスの GC Alloc = 0 B を達成する設計と計測",
)

# 2. 02_why_nonalloc.png
c = deck.new_slide("Android メインのリズムアクションで NonAlloc が必須な理由", "02_why_nonalloc.png")
steps = [
    ("① 毎フレームの new", "Update / 判定ループで\nヒープにゴミが蓄積", ACC),
    ("② GC 発動", "ヒープ上限に達し\n不要メモリ回収が走る", COLORS["PU"]),
    ("③ GC スパイク", "ゲーム処理が一時停止\n（数 ms〜数十 ms）", COLORS["NG"]),
    ("④ 体験破綻", "フレーム落ち・入力漏れ\n音ズレ・判定ズレ発生", COLORS["NG"]),
]
for i, (head, desc, col) in enumerate(steps):
    x = 80 + i * 445
    c.box((x, 220, x + 405, 520), fill=COLORS["CARD"], outline=col, width=4)
    c.ctext(x + 202, 260, head, size=34, fill=col)
    c.ctext(x + 202, 355, desc, size=28, fill=COLORS["INK"])
    if i < 3:
        c.text((x + 414, 345), "→", size=40, fill=COLORS["MUTE"])
c.box((80, 600, 1840, 740), fill=(235, 246, 240), outline=COLORS["OK"], width=4)
c.ctext(960, 648, "ホットパス（毎フレーム動く処理）では「1 バイトも確保しない（GC Alloc = 0 B）」＝ NonAlloc が必須", size=34, fill=COLORS["OK"])
deck.save(c, "02_why_nonalloc.png")

# 3. 03_stack_heap_boxing.png
deck.compare_slide(
    "03_stack_heap_boxing.png",
    "スタック vs ヒープ と ボクシングの罠",
    {
        "title": "スタック（値型） vs ヒープ（参照型）",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "スタック：int / float / struct（自動解放・0 B）",
            "ヒープ：class / string / 配列 / List<T>（GC 対象）",
            "ローカルの struct だけでは解決しない罠がある",
        ],
    },
    {
        "title": "要注意：ボクシング（Boxing）の 3 罠",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "文字列連結：\"Count: \" + count で値型を箱詰め",
            "interface 代入：IMyInterface x = myStruct;",
            "非ジェネリックコレクションへの格納でヒープ確保",
        ],
    },
)

# 4. 04_csharp_zero_alloc.png
deck.bullets_slide(
    "04_csharp_zero_alloc.png",
    "C# 言語機能によるゼロアロケーション 4 種の神器",
    [
        ("① readonly struct", "値型を不変にし、in 参照時の不要な防御的コピーを防ぐ"),
        ("② readonly ref struct", "スタック限定 DTO。フィールド保持・ボクシング・await 跨ぎをコンパイルエラーで禁止"),
        ("③ in パラメータ", "大きな構造体を値コピーせず、読み取り専用参照で渡す（コピーコスト 0）"),
        ("④ Span<T> / ReadOnlySpan<T>", "事前確保配列の有効範囲だけを新規コピーなし・0 B で切り出して渡す"),
    ],
)

# 5. 05_unity_nonalloc_5tips.png
deck.bullets_slide(
    "05_unity_nonalloc_5tips.png",
    "ホットパスで実践すべき 5 つのテクニック",
    [
        ("① NonAlloc 物理 API", "OverlapSphereNonAlloc / RaycastNonAlloc に事前確保した固定長配列を使い回す"),
        ("② List<T>(capacity) + Clear()", "初期化時に容量を確保し、毎フレーム .Clear() で再利用する（配列解放なし）"),
        ("③ 具象型ループ & static ラムダ", "IEnumerable 経由の foreach や外部変数キャプチャによるクロージャ確保を避ける"),
        ("④ ZString / StringBuilder + 変化時更新", "毎フレーム文字列生成をやめ、値変化時のみ ZString 等で更新する"),
        ("⑤ 標準 LINQ 禁止 → for / ZLinq", "標準 LINQ はイテレータを確保するため、for ループか ZLinq を使う"),
    ],
)

# 6. 06_code_before.png
deck.code_slide(
    "06_code_before.png",
    "Before：毎フレーム GC Alloc が出る悪いコード",
    [
        "public sealed class BadAllocScanner : MonoBehaviour",
        "{",
        "    private void Update()",
        "    {",
        "        // NG①: 毎フレーム Collider[] をヒープ確保",
        "        Collider[] hits = Physics.OverlapSphere(transform.position, _radius);",
        "        // NG②: LINQ + クロージャがヒープ確保",
        "        var validCount = hits.Where(h => h.CompareTag(_targetTag)).Count();",
        "        // NG③: class 生成と文字列補間でゴミ量産",
        "        var summary = new HitSummary(validCount);",
        "        _label.text = $\"Hits: {summary.Count}\";",
        "    }",
        "}",
    ],
    notes=[
        ("NG① OverlapSphere", "配列を毎フレーム新規生成", COLORS["NG"]),
        ("NG② LINQ+クロージャ", "イテレータとキャプチャで確保", COLORS["NG"]),
        ("NG③ new + 文字列補間", "毎フレーム string と class を生成", COLORS["NG"]),
    ],
    hl={5, 7, 9, 10},
)

# 7. 07_code_after.png
deck.code_slide(
    "07_code_after.png",
    "After：GC Alloc = 0 B の NonAlloc コード",
    [
        "public readonly struct ScanQuery { /* 検索パラメータ */ }",
        "public readonly ref struct ScanResultDto { public readonly ReadOnlySpan<Collider> Hits; }",
        "",
        "public sealed class GoodNonAllocScanner : MonoBehaviour",
        "{",
        "    private readonly Collider[] _hitBuffer = new Collider[32];",
        "    private void Scan(in ScanQuery query)",
        "    {",
        "        int count = Physics.OverlapSphereNonAlloc(",
        "            query.Origin, query.Radius, _hitBuffer);",
        "        var span = _hitBuffer.AsSpan(0, count);",
        "        for (int i = 0; i < span.Length; i++)",
        "        {",
        "            if ((span[i].transform.position - query.Origin).sqrMagnitude <= query.RadiusSq) { ... }",
        "        }",
        "    }",
        "}",
    ],
    notes=[
        ("固定長バッファ再利用", "Awake/初期化で 1 回だけ確保", COLORS["OK"]),
        ("AsSpan + in パラメータ", "スライスも引数渡しも 0 B", COLORS["OK"]),
        ("sqrMagnitude 比較", "平方根計算を避けてさらに高速化", COLORS["OK"]),
    ],
    hl={0, 1, 5, 8, 10, 13},
)

# 8. 08_profiler_guide.png
deck.bullets_slide(
    "08_profiler_guide.png",
    "勘で最適化しない！Unity Profiler 計測手順",
    [
        ("① Profiler を開いて再生", "Window > Analysis > Profiler を開き、対象シーンを Play する"),
        ("② CPU Usage → Hierarchy ビュー", "上段で CPU Usage を選択し、下段ペインを Hierarchy へ切り替える"),
        ("③ GC Alloc 列で降順ソート", "自分の Update / スクリプト行が何 B 確保しているか数値で特定する"),
        ("④ Deep Profile で行レベル特定", "改善前（数百 B）→ 改善後（0 B）を必ず実測値で比較確認する"),
    ],
    lead="「推測するな、計測せよ」— 改善前後を GC Alloc 列の数値で証明する",
)

# 9. 09_exercise_guide.png
deck.table_slide(
    "09_exercise_guide.png",
    "実践演習：Profiler で GC Alloc を計測し 0 B に改善する",
    ["項目", "内容"],
    [
        ["ブランチ", "feature/training/<自分の名前>（第0章から継続）"],
        ["シーン", "Assets/Training/Scenes/Basics/Ch07_PerformanceNonAlloc.unity"],
        ["作業場所", "Assets/Training/Scripts/Basics/Workspace/Ch07/ (KillChord.Training.Sample)"],
        ["スターター参考", "Assets/Training/Scripts/Basics/Starters/Ch07/"],
        ["手順①②", "BadAllocScanner の GC Alloc を計測 → GoodNonAllocScanner で 0 B を確認"],
        ["手順③④", "文字列補間 1 行混入で 0 B 崩壊を観察 → 除去して 0 B に戻しコミット"],
    ],
    col_ratios=[0.24, 0.76],
)

# 10. 10_summary_quiz.png
deck.compare_slide(
    "10_summary_quiz.png",
    "第7章 まとめ と 確認クイズ",
    {
        "title": "第7章のまとめ",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "リズムゲームで GC スパイクは致命的（0 B 必須）",
            "readonly ref struct / in / ReadOnlySpan を活用",
            "NonAlloc 物理 API・Clear 再利用・ZString/ZLinq",
            "必ず Unity Profiler で GC Alloc = 0 B を実測",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第7章末の確認クイズ 15 問に挑戦",
            "これで C# 設計ツール＆パフォーマンス編は完了",
            "次回 PRG-08: 第8章 クリーンアーキテクチャと6レイヤー",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
