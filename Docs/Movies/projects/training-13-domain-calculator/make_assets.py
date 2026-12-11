"""PRG-13 プログラマー実践① Domain層 Calculator設計 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["green"]
deck = SlideDeck(OUT, "実践① Domain Calculator", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "Domain 層 Calculator 設計",
    "PRG-13 / Functional Core, Imperative Shell と参照透過性",
    series="プログラマー実践①",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4 章構成）",
    [
        ("1. Functional Core, Imperative Shell", "純粋関数の核（Domain）と手続き・副作用の殻（Application）"),
        ("2. Entity・VO vs static Calculator", "単体型に持たせる計算と複数要素横断計算の境界"),
        ("3. 参照透過性の厳守（5 ルール）", "乱数・時刻・ログ・可変 static・UnityEngine.Mathf の排除"),
        ("4. AttackPipeline 共存と実例", "CriticalStep / DamageExecutor の Before/After と CG-055"),
    ],
)

# 3. 13-1_functional_core.png
deck.compare_slide(
    "13-1_functional_core.png",
    "Functional Core, Imperative Shell とは",
    {
        "title": "Domain 層（Functional Core）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "Pure C#（UnityEngine 非依存）",
            "副作用ゼロ・決定論的（入力が同じなら結果も同じ）",
            "乱数・時刻・ログ・状態書き換えを行わない",
            "EditMode 単体テストを高速・安定に実行可能",
        ],
    },
    {
        "title": "Application 層（Imperative Shell）",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "乱数・現在時刻・外部状態の収集（オーサリング）",
            "Domain Calculator を呼び出して結果を取得",
            "Entity の状態更新・ログ出力・イベント通知を実行",
            "手続的な段取りと順序制御を担当する",
        ],
    },
)

# 4. 13-2_domain_roles.png
deck.table_slide(
    "13-2_domain_roles.png",
    "Domain 層 3 つのクラスロール（2026-12-08 拡張）",
    ["ロール", "型・定義形式", "責務・用途"],
    [
        ["Entity", "sealed class", "ID と可変状態、単体インスタンスの不変条件を保持"],
        ["ValueObject (VO)", "readonly struct", "不変の値とバリデーション、単体単位変換"],
        ["Calculator（新設）", "public static class", "複数要素・複数ルールをまたぐステートレス純粋計算"],
    ],
    col_ratios=[0.24, 0.24, 0.52],
    note=("配置と CG-058", "1.Domain/<Module>/（KillChord.Runtime.Domain.<Module>）。状態を持たないため CG-058 違反にならない"),
)

# 5. 13-3_responsibility_boundary.png
deck.compare_slide(
    "13-3_responsibility_boundary.png",
    "Entity / VO に残すもの vs Calculator に逃がすもの",
    {
        "title": "Entity / VO に残す（単体完結）",
        "color": ACC,
        "bg": (235, 242, 252),
        "lines": [
            "HP <= 0 かを判定する IsDead プロパティ",
            "値の範囲を制限するクランプ処理",
            "AttackRecoveryBeats.ToInterval の単位変換",
            "その型単体の不変条件だけで完結する処理",
        ],
    },
    {
        "title": "Calculator に切り出す（複数横断）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "攻撃力・クリティカル率・強制フラグ・倍率の計算",
            "バリア残量・確定ダメージ・被弾可否からの吸収計算",
            "距離減衰など複数パラメータ・ルールが交差する式",
            "1 つの型に押し込むと責務が濁る計算すべて",
        ],
    },
)

# 6. 13-4_referential_transparency.png
deck.bullets_slide(
    "13-4_referential_transparency.png",
    "Calculator で厳守する参照透過性 5 ルール",
    [
        ("① 可変 static フィールド禁止", "置いてよいのは const または static readonly のみ"),
        ("② UnityEngine.Random / Time.time 禁止", "乱数や経過時間は必ず呼び出し元（App 層）から引数で注入する"),
        ("③ DevLog.Log / イベント発火禁止", "ログや通知などの副作用はすべて戻り値を受け取った App 層で行う"),
        ("④ 引数の破壊的変更禁止 / ⑤ Mathf 禁止", "値型・readonly struct・in を用い、数学関数は System.Math / MathF を使う"),
    ],
)

# 7. 13-5_ok_ng_purity.png
deck.compare_slide(
    "13-5_ok_ng_purity.png",
    "OK / NG 比較：乱数・ログ・Mathf の扱い",
    {
        "title": "NG: 副作用とエンジン依存が混在",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "UnityEngine.Random.value < chance を内部で呼ぶ",
            "DevLog.Log(\"Critical!\") を計算関数に直書き",
            "Mathf.Max(0f, dmg) で UnityEngine に依存",
            "→ テストでクリティカル発生を再現できない",
        ],
    },
    {
        "title": "OK: 引数注入 + MathF + 結果 VO",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "float randomValue を引数で受け取る",
            "MathF.Max(0f, dmg) で Pure C# 完結",
            "CriticalCalculationResult (readonly struct) を返す",
            "→ randomValue=0f / 0.99f で境界値を即検証可",
        ],
    },
)

# 8. 13-6_pipeline_coexistence.png
deck.table_slide(
    "13-6_pipeline_coexistence.png",
    "AttackPipeline / IAttackStep との役割分担",
    ["レイヤー", "主なクラス・型", "役割"],
    [
        ["1. Domain", "BattleDamageCalculator + 結果 VO", "純粋計算と結果保持（CG-055: 1 ファイル 1 公開型）"],
        ["2. Application", "AttackPipeline / WeaponDamage / Critical", "状態収集・乱数採番・Calculator 呼出・ログ"],
        ["2. Application", "OutOfRangeStep / Attack & DamageExecutor", "計算結果を用いた HP / バリア更新と通知"],
        ["Editor", "TracingAttackStep", "IAttackStep 外側からのトレース（変更不要）"],
    ],
    col_ratios=[0.18, 0.42, 0.40],
)

# 9. 13-7_before_after_critical.png
deck.compare_slide(
    "13-7_before_after_critical.png",
    "Before / After①：CriticalStep の乱数分離",
    {
        "title": "Before（混在）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "CriticalStep.Execute 内で Random.value を直接参照",
            "倍率計算・強制判定・ログが 1 メソッドに同居",
            "旧 AttackCalculator は App 層で可変型を直接参照",
        ],
    },
    {
        "title": "After（分離）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "CriticalStep が StatusEffectSystem 補正と乱数を収集",
            "BattleDamageCalculator.CalculateCritical(dmg, chance,",
            "  randomValue, isForced, multiplier) へ 5 引数で委譲",
        ],
    },
)

# 10. 13-8_before_after_barrier.png
deck.compare_slide(
    "13-8_before_after_barrier.png",
    "Before / After②：DamageExecutor のバリア吸収分離",
    {
        "title": "Before（計算と状態適用が同居）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "DamageExecutor 内でバリア減算と残ダメージを計算",
            "同じ場所で TakeDamage と NotifyDamageTaken を実行",
            "ConfirmedDamage 等でもステップ内にログが混在",
        ],
    },
    {
        "title": "After（計算抽出 + 適用専念）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "CalculateBarrierAbsorption(incoming, barrier, confirmed,",
            "  canTakeDamage) で BarrierAbsorptionResult を算出",
            "DamageExecutor は返却値で減算・HP適用・通知のみ実行",
        ],
    },
)

# 11. 13-9_calculator_code.png
deck.code_slide(
    "13-9_calculator_code.png",
    "実装例：BattleDamageCalculator と結果 VO（CG-055 準拠）",
    [
        "// BattleDamageCalculator.cs（1 ファイル 1 公開型）",
        "public static class BattleDamageCalculator",
        "{",
        "    public static CriticalCalculationResult CalculateCritical(",
        "        float currentDamage, float criticalChance, float randomValue,",
        "        bool isCriticalForced, float criticalDamageMultiplier)",
        "    {",
        "        bool isCritical = isCriticalForced || randomValue < criticalChance;",
        "        float raw = isCritical ? currentDamage * criticalDamageMultiplier : currentDamage;",
        "        return new CriticalCalculationResult(MathF.Max(0f, raw), isCritical);",
        "    }",
        "}",
        "// CriticalCalculationResult.cs（別ファイルに分離）",
        "public readonly struct CriticalCalculationResult { ... }",
    ],
    notes=[
        ("Pure C# 完結", "System.MathF のみ使用し参照透過", COLORS["OK"]),
        ("CG-055 準拠", "結果 VO は必ず別ファイルへ分離", COLORS["PU"]),
    ],
    hl={1, 7, 9, 13},
)

# 12. 13-10_pitfalls.png
deck.bullets_slide(
    "13-10_pitfalls.png",
    "実務での落とし穴とレビュー観点",
    [
        ("① 可変インターフェースを引数に渡さない", "IAttacker / IDefender のまま渡さず、必要な数値・readonly struct に分解する"),
        ("② 結果 VO を 1 ファイルに詰め込まない", "CG-055「1 ファイル 1 公開型」に違反するため必ず別ファイルにする"),
        ("③ Calculator 内に DevLog.Log を書かない", "ConfirmedDamage のようなステップ内ログも含め、ログは App 層に出す"),
        ("④ EditMode 境界値テストをセットで書く", "ダメージ 0・確率 0/1・バリア超過とちょうど一致の境界値を必ず網羅する"),
    ],
)

# 13. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：Domain 層 Calculator 設計のチェックリスト",
    [
        ("① 核と殻の分離", "複数要素が絡む純粋計算は Domain の public static class に集約"),
        ("② App 層のオーサリング", "乱数・時刻・状態更新・ログ・通知は Application 層が担当"),
        ("③ 参照透過性の徹底", "System.MathF ＋ readonly struct ＋ 引数注入で Pure C# 完結"),
        ("④ EditMode 単体テスト", "境界値テストを KillChord.Tests.EditMode に必ず追加する"),
    ],
)

deck.credit_slide()
deck.verify_all()
