using System;

namespace KillChord.Runtime.Domain.Persistent.Experiment
{
    /// <summary>
    ///     「戦闘中にゲージばかり見る問題」の改善案のうち、試遊で切り替えられる案の一覧です。
    ///     値はビットの位置で、保存した設定と対応するため、既存の値を変えないでください。
    /// </summary>
    [Flags]
    public enum GaugeGazeExperimentFeature
    {
        None = 0,

        /// <summary>
        ///     旧版の保存値で使っていた、スキル入力のJustボーナスの案です。
        ///     本番に組み込んだため切り替えには使わず、保存値のビットを空けておくためにだけ残します。
        /// </summary>
        SkillJustBonus = 1 << 0,

        /// <summary>
        ///     旧版の保存値で使っていた、Justのときだけコンボを増やす案です。
        ///     本番に組み込んだため切り替えには使わず、保存値のビットを空けておくためにだけ残します。
        /// </summary>
        JustOnlyCombo = 1 << 1,

        /// <summary>
        ///     旧版の保存値で使っていた、スキルゲージをリズムゲージの上に置く案です。
        ///     本番に組み込んだため切り替えには使わず、保存値のビットを空けておくためにだけ残します。
        /// </summary>
        SkillGaugeEmphasis = 1 << 2,

        /// <summary> リズムゲージの波（ブロックの伸び縮み）を小さくする。 </summary>
        GaugeWaveReduction = 1 << 3,

        /// <summary>
        ///     旧版の保存値で使っていた、移動・回避・硬直を調整する案です。
        ///     値をアセットに組み込んだため切り替えには使わず、保存値のビットを空けておくためにだけ残します。
        /// </summary>
        MovementTuning = 1 << 4,

        /// <summary> リズムゲージの長さを1小節にし、伸びきったあと中央から消えてタイムアウトする。 </summary>
        OneBarGauge = 1 << 5,

        /// <summary> リズムUIの見た目の案：リズムゲージを画面の中央に置く。 </summary>
        CenteredGauge = 1 << 6,

        /// <summary> リズムUIの見た目の案：ゲージを外側から内側へ向かって伸ばす。 </summary>
        InwardGauge = 1 << 7,

        /// <summary>
        ///     旧版の保存値で使っていた、1小節を24段階にする案です。
        ///     今は <see cref="GaugeGazeExperimentSettings.GaugeStepsPerBar"/> で分割数を選ぶため、保存値の読み替えにだけ使います。
        /// </summary>
        TwentyFourStepGauge = 1 << 8,

        /// <summary> リズムUIの見た目の案：Justがあるバーを特別なデザインにし、今のJustの範囲のUIをなくす。 </summary>
        JustBarDesign = 1 << 9,

        /// <summary> リズムUIの見た目の案：旧リズムUIのリング型を大きくして、画面の中央に出す。 </summary>
        LargeRing = 1 << 10,

        /// <summary> リズムUIの見た目の案：画面全体の外周に沿ったリングを出す。 </summary>
        ScreenEdgeRing = 1 << 11,

        /// <summary>
        ///     旧版の保存値で使っていた、リズムゲージの波を立てたままにし、タイムアウトでまとめて戻す案です。
        ///     やめて1小節のゲージを中央から消す表示に戻したため切り替えには使わず、保存値のビットを空けておくためにだけ残します。
        /// </summary>
        StandingWave = 1 << 12,

        /// <summary> リズムUIの見た目の案：画面の外周の上の辺の中央から左右に分かれて進み、下の辺の中央で合流する半周のリングを出す。 </summary>
        HalfScreenEdgeRing = 1 << 13,
    }
}
