"""PRG-16 プログラマー実践④ GCスパイク対策・ライフサイクル管理とEditModeテスト 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["green"]
deck = SlideDeck(OUT, "実践④ GC・ライフサイクル・テスト", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "GC対策・ライフサイクル・テスト",
    "PRG-16 / NonAlloc・ZLinq/ZString・UniTask統一・EditMode単体テスト",
    series="プログラマー実践④",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. GC スパイク対策（NonAlloc・ZLinq/ZString・禁止 API）",
        "2. IDisposable・R3 購読解除と Shutdown 例外耐性",
        "3. UniTask 統一・SKC0016 と CancellationToken 伝播",
        "4. KillChord.Tests.EditMode での単体テスト手順",
    ],
)

# 3. 16-1_why_gc_hurts.png
deck.bullets_slide(
    "16-1_why_gc_hurts.png",
    "リズムアクションで GC スパイクが致命的な理由",
    [
        ("60fps ＝ 1 フレーム 16.6ms", "GC 停止が走ると数十 ms 固まり、リズム判定と描画が飛ぶ"),
        ("毎フレームの数百バイトが命取り", "小さな Alloc の積み重ねが数秒で大きなスパイクになる"),
        ("禁止 API（CG-071 / CG-072）", "Find*Object* 系（CG-071）と Camera.main（CG-072）は使用禁止"),
    ],
)

# 4. 16-2_nonalloc_zlinq.png
deck.compare_slide(
    "16-2_nonalloc_zlinq.png",
    "OK / NG 比較：毎フレーム Alloc 回避テクニック",
    {
        "title": "NG：毎フレームゴミを出す",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "Physics.OverlapSphere(...) の配列確保",
            "enemies.Where(...).ToList()（標準 LINQ）",
            "$\"{hp}/{maxHp}\" の文字列補間を Update 実行",
        ],
    },
    {
        "title": "OK：ゼロアロケーション",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "Physics.OverlapSphereNonAlloc(pos, r, _buf)",
            "ZLinq または素の for ループ",
            "ZString.Format と事前確保バッファの再利用",
        ],
    },
)

# 5. 16-3_alloc_checklist.png
deck.table_slide(
    "16-3_alloc_checklist.png",
    "よくある隠れ Alloc と SKC 推奨代替手段",
    ["用途", "推奨代替手段", "規約・補足"],
    [
        ["物理判定", "Physics.*NonAlloc 系", "事前確保バッファを使い回す"],
        ["コレクション操作", "ZLinq / for ループ", "ToList()・クロージャ確保を回避"],
        ["文字列整形", "ZString.Format", "UI 更新やログ生成の Alloc 削減"],
        ["Tween アニメ", "LitMotion", "CG-062 推奨ライブラリ"],
        ["サービス取得", "ServiceLookup.GetOrNull / TryGet", "CG-056 準拠・毎フレーム検索回避"],
        ["層間 DTO", "readonly ref struct ＋ in", "スタック確保で GC Alloc 0 byte"],
    ],
    col_ratios=[0.24, 0.38, 0.38],
)

# 6. 16-4_disposable_r3.png
deck.compare_slide(
    "16-4_disposable_r3.png",
    "IDisposable と R3 ReactiveProperty 購読解除",
    {
        "title": "NG：購読解除漏れ",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "Subscribe(...) の戻り値を捨てる",
            "シーン遷移後も購読・CTS が生き残る",
            "二重実行やメモリリークの 9 割の原因",
        ],
    },
    {
        "title": "OK：破棄経路をその場で紐付け",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "MonoBehaviour: .RegisterTo(destroyCancellationToken)",
            "Pure C#: CompositeDisposable ＋ IDisposable",
            "Dispose() で購読と CTS を一括解放",
        ],
    },
)

# 7. 16-5_shutdown_resilience.png
deck.code_slide(
    "16-5_shutdown_resilience.png",
    "Shutdown() 逆順破棄と例外耐性パターン",
    [
        "public void Shutdown() {",
        "    for (int i = _modules.Count - 1; i >= 0; i--) {",
        "        try {",
        "            _modules[i]?.Dispose();",
        "        }",
        "        catch (Exception ex) {",
        "            Debug.LogException(ex);",
        "        }",
        "    }",
        "    _modules.Clear();",
        "}",
    ],
    notes=[
        ("逆順破棄", "初期化と逆順（LIFO）で安全に解放"),
        ("例外保護", "1個の例外で後続が止まるカスケード漏れ防止", COLORS["OK"]),
    ],
    hl={1, 3, 6},
)

# 8. 16-6_unitask_policy.png
deck.bullets_slide(
    "16-6_unitask_policy.png",
    "2026-12-08 確定：UniTask 統一と SKC0016",
    [
        ("① UniTask / UniTask<T> へ統一", "非同期メソッドの戻り値型をプロジェクト標準へ統一"),
        ("② UniTaskVoid.Forget() 放置禁止", "例外消失やキャンセル不能を防ぐ"),
        ("③ タイマーは Tick(float deltaTime) 駆動", "クールタイム等はポーズ・タイムスケールと整合させる"),
        ("④ Roslyn アナライザ SKC0016", "async void は入口限定・Cancel 以外を Debug.LogException"),
    ],
)

# 9. 16-7_ct_propagation.png
deck.code_slide(
    "16-7_ct_propagation.png",
    "CancellationToken 伝播と非同期ロードキャンセル",
    [
        "using var linked = CancellationTokenSource",
        "    .CreateLinkedTokenSource(ct, destroyCancellationToken);",
        "AssetHandle handle = default;",
        "try {",
        "    handle = await LoadAsync(key, linked.Token);",
        "    linked.Token.ThrowIfCancellationRequested();",
        "}",
        "catch (OperationCanceledException) {",
        "    handle.ReleaseIfValid(); // 途中破棄で解放",
        "    throw;",
        "}",
    ],
    notes=[
        ("Linked CTS", "外部 ct とオブジェクト破棄の両方で中断"),
        ("ハンドル解放", "using で CTS 解放・中断時はロード物も解放", COLORS["OK"]),
    ],
    hl={1, 4, 8},
)

# 10. 16-8_editmode_overview.png
deck.bullets_slide(
    "16-8_editmode_overview.png",
    "KillChord.Tests.EditMode の役割とメリット",
    [
        ("配置先", "KillChord.Tests.EditMode.asmdef 配下に作成"),
        ("超高速実行", "Play モード起動不要でミリ秒単位に何百件も実行"),
        ("対象層", "Domain（Entity/VO/Calculator）と App 層の Pure C# ロジック"),
        ("AI 回帰検証", "uloop-run-tests でエージェントからも自律実行可能"),
    ],
)

# 11. 16-9_editmode_code.png
deck.code_slide(
    "16-9_editmode_code.png",
    "EditMode 単体テスト実例（NUnit / AAA パターン）",
    [
        "[TestFixture]",
        "public sealed class BattleDamageCalculatorTests {",
        "    [Test]",
        "    public void CalculateCritical_WhenZeroRandom_ReturnsCrit() {",
        "        // Arrange",
        "        const float dmg = 100f;",
        "        // Act",
        "        var res = BattleDamageCalculator.CalculateCritical(",
        "            dmg, 0.25f, 0.0f, false, 1.5f);",
        "        // Assert",
        "        Assert.That(res.IsCritical, Is.True);",
        "        Assert.That(res.Damage, Is.EqualTo(150f).Within(0.001f));",
        "    }",
        "}",
    ],
    notes=[
        ("AAA 構造", "Arrange / Act / Assert で意図を明確化"),
        ("許容誤差", "float 比較は .Within(0.001f) を付ける", COLORS["OK"]),
    ],
    hl={3, 10, 11},
)

# 12. 16-10_test_tips.png
deck.bullets_slide(
    "16-10_test_tips.png",
    "テスト作成の実務ポイント 4 選",
    [
        ("① 1 テスト 1 観点", "メソッド名で「条件と期待結果」が伝わるように書く"),
        ("② 境界値を必ず含める", "0・負数・上限値・null・タイムアウトを網羅"),
        ("③ 外部依存は Fake / Stub", "出力ポートにテスト用実装を注入して純粋に検証"),
        ("④ PR 前に全緑を確認", "Unity Test Runner で対象テストの Pass を確認"),
    ],
)

# 13. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：品質と安定性を守る 4 つの習慣",
    [
        "1. 毎フレーム Alloc ゼロ（NonAlloc・ZLinq・ZString・禁止API）",
        "2. 購読解除（destroyCT / CompositeDisposable）＋ Shutdown 例外保護",
        "3. UniTask 統一・LinkedTokenSource 伝播・SKC0016 遵守",
        "4. Pure C# ロジックは KillChord.Tests.EditMode で境界値検証",
    ],
)

# 14. credit.png
deck.credit_slide("credit.png")
deck.verify_all()
