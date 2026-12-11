"""PRG-05 第5章 動画素材（assets/ のスライド画像）を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "第5章 非同期処理", accent=ACC, strict=True)

# 1. slide_01_title.png
deck.title_slide(
    "slide_01_title.png",
    "第5章 設計で使う C# の道具②",
    "非同期処理と Awaiter 系列（async/await・破棄時キャンセル・5種比較）",
)

# 2. slide_02_why_async.png
c = deck.new_slide("なぜ非同期処理が必要か？（メインスレッド 16.6ms の壁）", "slide_02_why_async.png")
c.box((80, 155, 1840, 465), fill=(253, 240, 232), outline=COLORS["NG"], width=4)
c.text((120, 180), "NG: 同期ブロック（Thread.Sleep(3000) / 巨大同期ロード）", size=34, fill=COLORS["NG"])
c.text((120, 245), "メインスレッド（60fps = 16.6ms/フレーム）が 3秒間完全に停止", size=30, fill=COLORS["INK"])
c.box((120, 315, 620, 425), fill=COLORS["CARD"], outline=COLORS["BORDER"], width=2)
c.ctext(370, 352, "Frame 1 (入力・描画)", size=28, fill=COLORS["INK"])
c.box((650, 315, 1340, 425), fill=(248, 215, 215), outline=COLORS["NG"], width=3)
c.ctext(995, 352, "3秒間 フリーズ（操作不能・描画停止）", size=30, fill=COLORS["NG"])
c.box((1370, 315, 1800, 425), fill=COLORS["CARD"], outline=COLORS["BORDER"], width=2)
c.ctext(1585, 352, "Frame 2 (遅延再開)", size=28, fill=COLORS["INK"])

c.box((80, 495, 1840, 820), fill=(235, 246, 240), outline=COLORS["OK"], width=4)
c.text((120, 520), "OK: 非同期処理（async / await）", size=34, fill=COLORS["OK"])
c.text((120, 585), "待機中はメインスレッドに制御を返し、毎フレーム描画・入力を継続 → 完了後に続きから再開", size=30, fill=COLORS["INK"])
c.box((120, 655, 600, 775), fill=COLORS["CARD"], outline=ACC, width=2)
c.ctext(360, 695, "待機開始 (await)", size=28, fill=ACC)
c.box((630, 655, 1310, 775), fill=COLORS["CARD"], outline=COLORS["OK"], width=2)
c.ctext(970, 695, "60fps 維持（演出・入力・ロード進行）", size=28, fill=COLORS["OK"])
c.box((1340, 655, 1800, 775), fill=COLORS["CARD"], outline=ACC, width=2)
c.ctext(1570, 695, "完了後、次の行を再開", size=28, fill=ACC)
deck.save(c, "slide_02_why_async.png")

# 3. slide_03_async_void_ng.png
deck.compare_slide(
    "slide_03_async_void_ng.png",
    "async / await の基本ルール と async void 禁止",
    {
        "title": "基本ルール（OK）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "メソッドに async 修飾子を付ける",
            "待機したい処理の前に await を書く",
            "メソッド末尾は慣習として Async を付ける",
            "戻り値は Task / ValueTask / Awaitable / UniTask",
        ],
    },
    {
        "title": "async void は原則禁止（NG）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "呼び出し元が await で完了を待てない",
            "多重実行や初期化順序バグの原因になる",
            "内部で起きた例外が try-catch に届かない",
            "未処理例外でクラッシュ・原因不明バグに直結",
        ],
    },
    footer="例外ラップ専用ラッパー以外で async void を書かない",
)

# 4. slide_04_cancellation.png
deck.bullets_slide(
    "slide_04_cancellation.png",
    "CancellationToken と destroyCancellationToken の必須性",
    [
        ("Destroy 後の再開事故", "待機中に GameObject が破棄されると MissingReferenceException が発生する"),
        ("対策①: 全非同期メソッドに CancellationToken を渡す", "待機 API（WaitForSecondsAsync 等）に必ずトークンを伝播させる"),
        ("対策②: destroyCancellationToken を渡す", "MonoBehaviour 破棄時に自動キャンセル。手動キャンセルは CreateLinkedTokenSource で連結"),
        ("対策③: OperationCanceledException を正常中断として処理", "手動作成した CancellationTokenSource は OnDestroy で必ず Dispose する"),
    ],
    lead="破棄後の参照事故をゼロにする 3 つの鉄則",
)

# 5. slide_05_awaiter_table.png
deck.table_slide(
    "slide_05_awaiter_table.png",
    "Awaiter 系列 5 種の比較表",
    ["種類", "GC Alloc", "Unity 親和性", "注意点・用途"],
    [
        ["Task / Task<T>", "あり（参照型）", "普通", ".NET 標準・ピュア C# 層向け。高頻度では負荷に注意"],
        ["ValueTask<T>", "同期完了時 0 B", "普通", "軽量構造体。同じインスタンスを 2 回 await 不可"],
        ["Unity 6 Awaitable", "極小〜ほぼ 0 B", "非常に高い", "Unity 標準。ピュア層持込禁止・2 回 await 不可"],
        ["UniTask / UniTask<T>", "完全 0 B", "非常に高い", "PlayerLoop 制御・WhenAll 豊富。2 回 await 不可"],
        ["Coroutine (IEnumerator)", "yield で発生", "高い", "戻り値・try-catch 不可。新規コードでは非推奨"],
    ],
    col_ratios=[0.24, 0.18, 0.16, 0.42],
    note=("重要ルール", "ValueTask / Awaitable / UniTask は同じインスタンスを 2 回 await してはいけない"),
)

# 6. slide_06_layer_guideline.png
deck.bullets_slide(
    "slide_06_layer_guideline.png",
    "SymphonyKillChord のレイヤー別使い分け指針",
    [
        ("① Composition 層の初期化処理 → Awaitable", "Start や destroyCancellationToken と直結するシーン起動処理は Unity 6 標準を優先"),
        ("② Application / Adaptor 層（ピュア C#） → Task / ValueTask", "UnityEngine 非依存を維持し、EditMode 単体テストを高速に回す"),
        ("③ View 演出・Infra ラッパー・NonAlloc 要求 → Awaitable / UniTask", "毎フレームやゼロアロケーション要件が厳しい箇所で使い分ける"),
        ("④ 新規コードで Coroutine は使わない", "戻り値と例外処理が扱えないため、Awaitable または Task 系に統一する"),
    ],
)

# 7. slide_07_code_validator.png
deck.code_slide(
    "slide_07_code_validator.png",
    "研修コード例①：ICountdownView と TrainingStageValidator",
    [
        "public interface ICountdownView { void ShowCount(int sec); }",
        "",
        "public sealed class TrainingStageValidator",
        "{",
        "    public ValueTask<bool> ValidateBeforeStartAsync(",
        "        int countdownSeconds, CancellationToken ct)",
        "    {",
        "        ct.ThrowIfCancellationRequested();",
        "        bool isValid = countdownSeconds > 0 && countdownSeconds <= 10;",
        "        return new ValueTask<bool>(isValid);",
        "    }",
        "}",
    ],
    notes=[
        ("契約は I から始める", "CG-036 に従い ICountdownView を定義"),
        ("同期完了は ValueTask<bool>", "即判定できるためヒープ確保 0 B で返せる", COLORS["OK"]),
        ("CancellationToken を受け取る", "中断要求を最初にチェックする"),
    ],
    source_path="Assets/Training/Scripts/Basics/（研修サンプル要約）",
    hl={9, 10, 14},
)

# 8. slide_08_code_runner.png
deck.code_slide(
    "slide_08_code_runner.png",
    "研修コード例②：TrainingCountdownRunner（Awaitable）",
    [
        "private void Start() => _ = RunWithExceptionHandlingAsync();",
        "",
        "private async Awaitable RunWithExceptionHandlingAsync()",
        "{",
        "    _manualCts = new CancellationTokenSource();",
        "    using var linked = CancellationTokenSource",
        "        .CreateLinkedTokenSource(destroyCancellationToken, _manualCts.Token);",
        "    try",
        "    {",
        "        for (int s = 5; s > 0; s--)",
        "            await Awaitable.WaitForSecondsAsync(1f, linked.Token);",
        "    }",
        "    catch (OperationCanceledException) { /* 正常な中断 */ }",
        "}",
        "private void OnDestroy() { _manualCts?.Cancel(); _manualCts?.Dispose(); }",
    ],
    notes=[
        ("async void を避ける", "例外境界を持つ Awaitable メソッドへ委譲"),
        ("トークン連結", "destroyCancellationToken + 手動キャンセル", COLORS["OK"]),
        ("OnDestroy 後片付け", "Cancel と Dispose でリーク防止", COLORS["OK"]),
    ],
    hl={5, 6, 10, 12, 14},
)

# 9. slide_09_handson_state.png
deck.table_slide(
    "slide_09_handson_state.png",
    "実践演習の前提状態・手順",
    ["項目", "内容"],
    [
        ["ブランチ", "feature/training/<自分の名前>（第0章から継続）"],
        ["シーン", "Assets/Training/Scenes/Basics/Ch05_AsyncAndAwaiter.unity"],
        ["作成先", "Assets/Training/Scripts/Basics/Workspace/Ch05/ (KillChord.Training.Sample)"],
        ["スターター参考", "Assets/Training/Scripts/Basics/Starters/Ch05/"],
        ["手順① 正常系", "CountdownTester で 5 秒カウント→スタートまで正常動作を確認"],
        ["手順② 破棄時確認", "再生 3 秒時点で Hierarchy から削除し、赤エラー 0 件＆中断ログを確認"],
    ],
    col_ratios=[0.24, 0.76],
)

# 10. slide_10_quiz_summary.png
deck.compare_slide(
    "slide_10_quiz_summary.png",
    "第5章 まとめ と 確認クイズ",
    {
        "title": "第5章のまとめ",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "async / await でメインスレッドをブロックしない",
            "async void 禁止 & destroyCancellationToken 徹底",
            "Composition は Awaitable、ピュア層は Task / ValueTask",
            "ゼロアロケーション要求箇所は Awaitable / UniTask",
        ],
    },
    {
        "title": "確認クイズ ＆ 次回予告",
        "color": COLORS["PU"],
        "bg": (253, 240, 232),
        "lines": [
            "PD（Notion）第5章末の確認クイズ 15 問を解く",
            "同じインスタンスの 2 回 await 禁止を定着させる",
            "次回 PRG-06: 第6章 イベント駆動（ReactiveProperty）",
        ],
    },
)

deck.credit_slide()
deck.verify_all()
