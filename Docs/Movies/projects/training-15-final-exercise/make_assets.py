"""PRG-15 第15章 総合演習 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "第15章 総合演習", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "第15章：総合演習",
    "PRG-15 / 全6レイヤー貫通・ハイスコア記録＆新記録演出",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. お題・前提状態（3つの関門）と全6レイヤー配置マップ",
        "2. Step 1〜3：Domain・Application・InfraStructure",
        "3. Step 4〜6：Adaptor・View・Composition 結線",
        "4. 5カテゴリ自己チェックリスト・PRドラフトと発展課題",
    ],
)

# 3. 15-1_mission_and_start.png
deck.bullets_slide(
    "15-1_mission_and_start.png",
    "総合演習のお題と開始前の3つの関門",
    [
        ("お題", "「ハイスコア記録＆新記録演出」を6レイヤー貫通＋NonAlloc DTO＋R3＋Awaitableで実装"),
        ("作業場所", "feature/training/<自分の名前>（develop厳禁） / TrainingSandbox.unity / Scripts/Sample/"),
        ("関門① コンパイル", "Unity Console のエラー・警告が 0 件であること"),
        ("関門② 動作・Git", "既存スコア加算が Play 動作し、git status に未整理差分がないこと"),
    ],
)

# 4. 15-2_six_layer_map.png
deck.table_slide(
    "15-2_six_layer_map.png",
    "全6レイヤー配置マップと依存方向",
    ["レイヤー", "主な型", "責務・ポイント"],
    [
        ["1.Domain", "HighScoreValue / HighScoreEntity", "負数ガード・厳格上回り判定（純粋C#）"],
        ["2.Application", "IHighScoreRepository / HighScoreRecorder", "永続化ポート定義と記録ユースケース"],
        ["5.InfraStructure", "PlayerPrefsHighScoreRepository / Asset", "技術詳細の隔離・読み取り専用設定"],
        ["3.Adaptor", "HighScoreViewDto / Controller / Presenter", "CQS分離と readonly ref struct DTO"],
        ["4.View", "HighScoreViewModel / HighScoreView", "R3購読・Awaitable新記録演出"],
        ["6.Composition", "TrainingHighScoreComposition", "DI結線・Partitura登録/解除ペア"],
    ],
    col_ratios=[0.22, 0.42, 0.36],
)

# 5. 15-3_step1_to_3.png
deck.code_slide(
    "15-3_step1_to_3.png",
    "Step 1〜3：Domain・Application・InfraStructure",
    [
        "// 1.Domain: public set禁止 (CG-051)",
        "public readonly struct HighScoreValue { /* >= 0 保証 */ }",
        "public sealed class HighScoreEntity {",
        "    public bool TryUpdate(HighScoreValue score) {",
        "        if (score.Value <= Current.Value) return false;",
        "        Current = score; return true;",
        "    }",
        "}",
        "// 2.Application: CG-041 に沿う Recorder 命名",
        "public sealed class HighScoreRecorder { /* Load/Update/Save */ }",
        "// 5.InfraStructure: CG-033 定数 / CG-070 SO読み取り専用",
        "private const string HIGH_SCORE_KEY = \"Training.HighScore\";",
    ],
    notes=[
        ("厳格上回り", "同点・下回りは false を返して更新しない"),
        ("依存隔離", "Domain / App は PlayerPrefs を一切知らない"),
    ],
    hl={3, 4, 9, 11},
)

# 6. 15-4_step4_adaptor.png
deck.code_slide(
    "15-4_step4_adaptor.png",
    "Step 4：Adaptor層（CQS分離とNonAlloc DTO）",
    [
        "// スタック確保で GC Alloc 0 byte",
        "public readonly ref struct HighScoreViewDto {",
        "    public readonly int HighScore;",
        "    public readonly bool IsNewRecord;",
        "}",
        "// in 参照渡しでコピーコスト抑制",
        "public interface IHighScoreViewModel {",
        "    void Apply(in HighScoreViewDto dto);",
        "}",
        "// CQS 分離",
        "// Command: HighScoreController.SubmitScore(...)",
        "// Query  : HighScorePresenter.Present(...)",
    ],
    notes=[
        ("NonAlloc", "readonly ref struct + in 引数でゼロアロケーション"),
        ("CQS分離", "入力(Controller)と表示変換(Presenter)を分ける", COLORS["OK"]),
    ],
    hl={1, 7, 10, 11},
)

# 7. 15-5_step5_6_view_comp.png
deck.code_slide(
    "15-5_step5_6_view_comp.png",
    "Step 5〜6：View層とComposition結線",
    [
        "// 4.View: CG-073 / destroyCancellationToken / SKC0016",
        "[AddComponentMenu(\"KillChord/View/Training/HighScoreView\")]",
        "public sealed class HighScoreView : MonoBehaviour {",
        "    async void PlayEffectAsync() {",
        "        try { await Awaitable.WaitForSecondsAsync(1f, destroyCancellationToken); }",
        "        catch (OperationCanceledException) { }",
        "        catch (Exception ex) { Debug.LogException(ex); }",
        "    }",
        "}",
        "// 6.Composition: CG-059 ロジック禁止・解除ペア必須",
        "Partitura.Register<HighScoreController>(_ctrl, ServiceLifetimeEnum.Scene);",
        "// OnDestroy: Partitura.Unregister<HighScoreController>(); _vm?.Dispose();",
    ],
    notes=[
        ("SKC0016", "async void は try/catch 必須・Cancel以外ログ", COLORS["NG"]),
        ("対実装", "Partitura.Register と Unregister + Dispose を対に"),
    ],
    hl={4, 6, 10, 11},
)

# 8. 15-6_checklist_and_pr.png
deck.table_slide(
    "15-6_checklist_and_pr.png",
    "PR提出前 5カテゴリ自己チェックリスト",
    ["カテゴリ", "確認項目"],
    [
        ["A. コンパイル・Play", "エラー/警告0・再起動ロード・同点不更新を実機確認"],
        ["B. NonAlloc", "Profiler で DTO 由来の GC Alloc 0 byte を確認"],
        ["C. 規約準拠", "CG-010〜080 および SKC0016 の違反なし"],
        ["D. 構造・破棄", "逆依存なし・Partitura 解除・ViewModel Dispose 漏れなし"],
        ["E. Git・PR衛生", ".meta 追従・不要差分なし・未確認を済みと書かない"],
    ],
    col_ratios=[0.26, 0.74],
    note=("重要ルール", ".github/PULL_REQUEST_TEMPLATE.md でドラフト作成。develop マージは厳禁"),
)

# 9. 15-7_stretch_goals.png
deck.bullets_slide(
    "15-7_stretch_goals.png",
    "余力がある人向け：3つの発展課題",
    [
        ("発展1：Fermata ポーズ追従", "新記録演出の待機を Fermata.Delay へ差し替え、ポーズ中の停止＆再開を確認"),
        ("発展2：EditMode 単体テスト", "HighScoreEntity の境界値検証＋モック IHighScoreRepository で保存呼出検証"),
        ("発展3：永続化拡張・HUD", "Manuscript 暗号化セーブへの移行、または Debug HUD への状態表示追加"),
    ],
)

# 10. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：6レイヤー貫通実装をやり切る4つの柱",
    [
        "1. Domain / Application を純粋に保ち、Infra で永続化を隔離",
        "2. readonly ref struct DTO＋in 渡しで GC Alloc 0 byte",
        "3. R3・Awaitable（Cancel付）・SKC0016・Partitura 対登録",
        "4. 5カテゴリ自己点検と誠実な PR ドラフト（develop 厳禁）",
    ],
)

# 11. credit.png
deck.credit_slide("credit.png")
deck.verify_all()
