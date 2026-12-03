using System;

namespace KillChord.Runtime.Domain.Persistent.Experiment
{
    /// <summary>
    ///     「戦闘中にゲージばかり見る問題」の改善案のうち、どれを有効にするかを表す値オブジェクトです。
    ///     試遊でプランナーが案ごとに前後を比べるために使います。
    /// </summary>
    public readonly struct GaugeGazeExperimentSettings : IEquatable<GaugeGazeExperimentSettings>
    {
        /// <summary>
        ///     有効にする案を指定して初期化します。
        /// </summary>
        /// <param name="enabledFeatures"> 有効にする案です。一覧にないビットは無視します。 </param>
        /// <param name="gaugeStepsPerBar"> リズムゲージの1小節の分割数です。0は既定の細かいバーです。 </param>
        /// <param name="attackRecoveryBeats"> 攻撃硬直（拍数）です。0以下はアセットの値を使います。 </param>
        /// <param name="moveRecoveryBeats"> 移動硬直（拍数）です。0以下はアセットの値を使います。 </param>
        public GaugeGazeExperimentSettings(
            GaugeGazeExperimentFeature enabledFeatures,
            int gaugeStepsPerBar = DEFAULT_GAUGE_STEPS_PER_BAR,
            float attackRecoveryBeats = USE_ASSET_RECOVERY_BEATS,
            float moveRecoveryBeats = USE_ASSET_RECOVERY_BEATS)
        {
            EnabledFeatures = enabledFeatures & ALL_FEATURES;
            GaugeStepsPerBar = Math.Clamp(gaugeStepsPerBar, DEFAULT_GAUGE_STEPS_PER_BAR, MAX_GAUGE_STEPS_PER_BAR);
            AttackRecoveryBeats = NormalizeRecoveryBeats(attackRecoveryBeats);
            MoveRecoveryBeats = NormalizeRecoveryBeats(moveRecoveryBeats);
        }

        /// <summary> 有効にしている案です。 </summary>
        public GaugeGazeExperimentFeature EnabledFeatures { get; }

        /// <summary> リズムゲージの1小節の分割数です。0は既定の細かいバーです。 </summary>
        public int GaugeStepsPerBar { get; }

        /// <summary> 移動・回避・硬直の調整の案で使う攻撃硬直（拍数）です。0はアセットの値を使います。 </summary>
        public float AttackRecoveryBeats { get; }

        /// <summary> 移動・回避・硬直の調整の案で使う移動硬直（拍数）です。0はアセットの値を使います。 </summary>
        public float MoveRecoveryBeats { get; }

        /// <summary> 分割数を決めず、既定の細かいバーで出すことを表す値です。 </summary>
        public const int DEFAULT_GAUGE_STEPS_PER_BAR = 0;

        /// <summary> 1小節の分割数の上限です。 </summary>
        public const int MAX_GAUGE_STEPS_PER_BAR = 96;

        /// <summary> 硬直をアセットの値のままにすることを表す値です。 </summary>
        public const float USE_ASSET_RECOVERY_BEATS = 0f;

        /// <summary> 硬直（拍数）の上限です。 </summary>
        public const float MAX_RECOVERY_BEATS = 4f;

        /// <summary> 議事録の値で試す、戦闘とゲージの案です。実験ブランチでは最初から有効にします。 </summary>
        public const GaugeGazeExperimentFeature DEFAULT_FEATURES =
            GaugeGazeExperimentFeature.SkillJustBonus
            | GaugeGazeExperimentFeature.JustOnlyCombo
            | GaugeGazeExperimentFeature.SkillGaugeEmphasis
            | GaugeGazeExperimentFeature.GaugeWaveReduction
            | GaugeGazeExperimentFeature.MovementTuning
            | GaugeGazeExperimentFeature.OneBarGauge
            | GaugeGazeExperimentFeature.StandingWave
            | GaugeGazeExperimentFeature.ClockTutorial;

        /// <summary> リングの形の案です。どれか1つだけを有効にできます。 </summary>
        public const GaugeGazeExperimentFeature RING_FEATURES =
            GaugeGazeExperimentFeature.LargeRing
            | GaugeGazeExperimentFeature.ScreenEdgeRing
            | GaugeGazeExperimentFeature.HalfScreenEdgeRing;

        /// <summary> リズムUIの見た目の案です。見比べるときだけ有効にするため、最初は無効にします。 </summary>
        public const GaugeGazeExperimentFeature LOOK_FEATURES =
            GaugeGazeExperimentFeature.CenteredGauge
            | GaugeGazeExperimentFeature.InwardGauge
            | GaugeGazeExperimentFeature.JustBarDesign
            | RING_FEATURES;

        /// <summary> 切り替えられる案の全てです。 </summary>
        public const GaugeGazeExperimentFeature ALL_FEATURES = DEFAULT_FEATURES | LOOK_FEATURES;

        /// <summary>
        ///     戦闘とゲージの案を全て有効にし、見た目の案を無効にした設定を作ります。実験ブランチの既定値です。
        /// </summary>
        /// <returns> 作った設定です。 </returns>
        public static GaugeGazeExperimentSettings CreateDefault()
        {
            return new GaugeGazeExperimentSettings(DEFAULT_FEATURES);
        }

        /// <summary>
        ///     指定した案が有効か判定します。
        /// </summary>
        /// <param name="feature"> 判定する案です。 </param>
        /// <returns> 有効な場合はtrue。 </returns>
        public bool IsEnabled(GaugeGazeExperimentFeature feature)
        {
            return feature != GaugeGazeExperimentFeature.None && (EnabledFeatures & feature) == feature;
        }

        /// <summary>
        ///     指定した案の有効・無効を変えた設定を作ります。
        ///     リングの形の案を有効にしたときは、もう一方のリングを無効にします。
        /// </summary>
        /// <param name="feature"> 変える案です。 </param>
        /// <param name="isEnabled"> 有効にする場合はtrue。 </param>
        /// <returns> 変えた後の設定です。 </returns>
        public GaugeGazeExperimentSettings WithFeature(GaugeGazeExperimentFeature feature, bool isEnabled)
        {
            GaugeGazeExperimentFeature features = EnabledFeatures;
            if (isEnabled && (feature & RING_FEATURES) != GaugeGazeExperimentFeature.None)
            {
                // リングの形は同時に1つしか出せないため、もう一方を無効にする。
                features &= ~RING_FEATURES;
            }

            features = isEnabled ? features | feature : features & ~feature;
            return new GaugeGazeExperimentSettings(features, GaugeStepsPerBar, AttackRecoveryBeats, MoveRecoveryBeats);
        }

        /// <summary>
        ///     リングの形を変えた設定を作ります。
        /// </summary>
        /// <param name="ringFeature"> 出すリングの案です。Noneならリングを出しません。 </param>
        /// <returns> 変えた後の設定です。 </returns>
        public GaugeGazeExperimentSettings WithRing(GaugeGazeExperimentFeature ringFeature)
        {
            GaugeGazeExperimentFeature features = (EnabledFeatures & ~RING_FEATURES) | (ringFeature & RING_FEATURES);
            return new GaugeGazeExperimentSettings(features, GaugeStepsPerBar, AttackRecoveryBeats, MoveRecoveryBeats);
        }

        /// <summary>
        ///     リズムゲージの1小節の分割数を変えた設定を作ります。
        /// </summary>
        /// <param name="stepsPerBar"> 1小節の分割数です。0は既定の細かいバーです。 </param>
        /// <returns> 変えた後の設定です。 </returns>
        public GaugeGazeExperimentSettings WithGaugeStepsPerBar(int stepsPerBar)
        {
            return new GaugeGazeExperimentSettings(EnabledFeatures, stepsPerBar, AttackRecoveryBeats, MoveRecoveryBeats);
        }

        /// <summary>
        ///     移動・回避・硬直の調整の案で使う硬直を変えた設定を作ります。
        /// </summary>
        /// <param name="attackRecoveryBeats"> 攻撃硬直（拍数）です。0以下はアセットの値を使います。 </param>
        /// <param name="moveRecoveryBeats"> 移動硬直（拍数）です。0以下はアセットの値を使います。 </param>
        /// <returns> 変えた後の設定です。 </returns>
        public GaugeGazeExperimentSettings WithRecoveryBeats(float attackRecoveryBeats, float moveRecoveryBeats)
        {
            return new GaugeGazeExperimentSettings(EnabledFeatures, GaugeStepsPerBar, attackRecoveryBeats, moveRecoveryBeats);
        }

        /// <summary>
        ///     今のリングの形の案を取得します。
        /// </summary>
        /// <returns> 有効なリングの案です。リングを出さない場合はNoneです。 </returns>
        public GaugeGazeExperimentFeature GetRing()
        {
            return EnabledFeatures & RING_FEATURES;
        }

        /// <summary>
        ///     設定が等しいか判定します。
        /// </summary>
        /// <param name="other"> 比較対象です。 </param>
        /// <returns> 等しい場合はtrue。 </returns>
        public bool Equals(GaugeGazeExperimentSettings other)
        {
            return EnabledFeatures == other.EnabledFeatures
                && GaugeStepsPerBar == other.GaugeStepsPerBar
                && AttackRecoveryBeats.Equals(other.AttackRecoveryBeats)
                && MoveRecoveryBeats.Equals(other.MoveRecoveryBeats);
        }

        /// <summary>
        ///     オブジェクトが等しいか判定します。
        /// </summary>
        /// <param name="obj"> 比較対象です。 </param>
        /// <returns> 等しい場合はtrue。 </returns>
        public override bool Equals(object obj)
        {
            return obj is GaugeGazeExperimentSettings other && Equals(other);
        }

        /// <summary>
        ///     ハッシュコードを取得します。
        /// </summary>
        /// <returns> ハッシュコードです。 </returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(EnabledFeatures, GaugeStepsPerBar, AttackRecoveryBeats, MoveRecoveryBeats);
        }

        /// <summary>
        ///     硬直の値を、使える範囲に収めます。0以下や有限でない値はアセットの値を使う値にします。
        /// </summary>
        /// <param name="beats"> 硬直（拍数）です。 </param>
        /// <returns> 収めた値です。 </returns>
        private static float NormalizeRecoveryBeats(float beats)
        {
            if (!float.IsFinite(beats) || beats <= 0f)
            {
                return USE_ASSET_RECOVERY_BEATS;
            }

            return Math.Min(beats, MAX_RECOVERY_BEATS);
        }
    }
}
