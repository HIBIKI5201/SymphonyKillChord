using KillChord.Runtime.Domain.Persistent.Experiment;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Experiment
{
    /// <summary>
    ///     ゲージ注視の改善案の切り替え設定を検証します。
    /// </summary>
    public sealed class GaugeGazeExperimentSettingsTests
    {
        /// <summary>
        ///     既定値では戦闘とゲージの案が有効で、見た目の案が無効であることを確認します。
        /// </summary>
        [Test]
        public void CreateDefault_EnablesGameplayFeaturesOnly()
        {
            GaugeGazeExperimentSettings settings = GaugeGazeExperimentSettings.CreateDefault();

            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.GaugeWaveReduction), Is.True);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.OneBarGauge), Is.True);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.CenteredGauge), Is.False);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.LargeRing), Is.False);
        }

        /// <summary>
        ///     やめた「波を立てたままにする案」が保存値に残っていても、無視することを確認します。
        /// </summary>
        [Test]
        public void Constructor_IgnoresRetiredStandingWave()
        {
            GaugeGazeExperimentSettings settings = new(
                GaugeGazeExperimentFeature.OneBarGauge | GaugeGazeExperimentFeature.StandingWave);

            Assert.That(settings.EnabledFeatures, Is.EqualTo(GaugeGazeExperimentFeature.OneBarGauge));
        }

        /// <summary>
        ///     リングの形を有効にすると、もう一方のリングが無効になることを確認します。
        /// </summary>
        [Test]
        public void WithFeature_RingShapesAreExclusive()
        {
            GaugeGazeExperimentSettings settings = GaugeGazeExperimentSettings.CreateDefault()
                .WithFeature(GaugeGazeExperimentFeature.LargeRing, true)
                .WithFeature(GaugeGazeExperimentFeature.ScreenEdgeRing, true);

            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.ScreenEdgeRing), Is.True);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.LargeRing), Is.False);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.GaugeWaveReduction), Is.True);
        }

        /// <summary>
        ///     半周のリングを有効にすると、ほかのリングが無効になることを確認します。
        /// </summary>
        [Test]
        public void WithFeature_HalfScreenEdgeRingIsExclusive()
        {
            GaugeGazeExperimentSettings settings = GaugeGazeExperimentSettings.CreateDefault()
                .WithFeature(GaugeGazeExperimentFeature.ScreenEdgeRing, true)
                .WithFeature(GaugeGazeExperimentFeature.HalfScreenEdgeRing, true);

            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.HalfScreenEdgeRing), Is.True);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.ScreenEdgeRing), Is.False);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.LargeRing), Is.False);
        }

        /// <summary>
        ///     バーの見た目の案は、ほかの案と一緒に有効にできることを確認します。
        /// </summary>
        [Test]
        public void WithFeature_BarLooksCanBeCombined()
        {
            GaugeGazeExperimentSettings settings = GaugeGazeExperimentSettings.CreateDefault()
                .WithFeature(GaugeGazeExperimentFeature.CenteredGauge, true)
                .WithFeature(GaugeGazeExperimentFeature.InwardGauge, true)
                .WithFeature(GaugeGazeExperimentFeature.JustBarDesign, true);

            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.CenteredGauge), Is.True);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.InwardGauge), Is.True);
            Assert.That(settings.IsEnabled(GaugeGazeExperimentFeature.JustBarDesign), Is.True);
        }

        /// <summary>
        ///     リングの形を選び直すと、前のリングが外れ、ほかの値が残ることを確認します。
        /// </summary>
        [Test]
        public void WithRing_ReplacesRingAndKeepsOtherValues()
        {
            GaugeGazeExperimentSettings settings = GaugeGazeExperimentSettings.CreateDefault()
                .WithGaugeStepsPerBar(16)
                .WithRing(GaugeGazeExperimentFeature.ScreenEdgeRing)
                .WithRing(GaugeGazeExperimentFeature.HalfScreenEdgeRing);

            Assert.That(settings.GetRing(), Is.EqualTo(GaugeGazeExperimentFeature.HalfScreenEdgeRing));
            Assert.That(settings.GaugeStepsPerBar, Is.EqualTo(16));
            Assert.That(settings.WithRing(GaugeGazeExperimentFeature.None).GetRing(),
                Is.EqualTo(GaugeGazeExperimentFeature.None));
        }

        /// <summary>
        ///     分割数と硬直の値が、案の切り替えで消えないことを確認します。
        /// </summary>
        [Test]
        public void WithFeature_KeepsStepsAndRecoveryBeats()
        {
            GaugeGazeExperimentSettings settings = GaugeGazeExperimentSettings.CreateDefault()
                .WithGaugeStepsPerBar(32)
                .WithRecoveryBeats(0.4f, 0.6f)
                .WithFeature(GaugeGazeExperimentFeature.CenteredGauge, true);

            Assert.That(settings.GaugeStepsPerBar, Is.EqualTo(32));
            Assert.That(settings.AttackRecoveryBeats, Is.EqualTo(0.4f));
            Assert.That(settings.MoveRecoveryBeats, Is.EqualTo(0.6f));
        }

        /// <summary>
        ///     範囲外の分割数と硬直が、使える値に収まることを確認します。
        /// </summary>
        [Test]
        public void Constructor_ClampsOutOfRangeValues()
        {
            GaugeGazeExperimentSettings settings = new(
                GaugeGazeExperimentSettings.DEFAULT_FEATURES,
                -5,
                -1f,
                float.NaN);

            Assert.That(settings.GaugeStepsPerBar, Is.EqualTo(GaugeGazeExperimentSettings.DEFAULT_GAUGE_STEPS_PER_BAR));
            Assert.That(settings.AttackRecoveryBeats, Is.EqualTo(GaugeGazeExperimentSettings.USE_ASSET_RECOVERY_BEATS));
            Assert.That(settings.MoveRecoveryBeats, Is.EqualTo(GaugeGazeExperimentSettings.USE_ASSET_RECOVERY_BEATS));
            Assert.That(
                settings.WithGaugeStepsPerBar(1000).GaugeStepsPerBar,
                Is.EqualTo(GaugeGazeExperimentSettings.MAX_GAUGE_STEPS_PER_BAR));
        }

        /// <summary>
        ///     分割数が違う設定は、等しくないと判定されることを確認します。
        /// </summary>
        [Test]
        public void Equals_ComparesStepsPerBar()
        {
            GaugeGazeExperimentSettings settings = GaugeGazeExperimentSettings.CreateDefault();

            Assert.That(settings.Equals(settings.WithGaugeStepsPerBar(24)), Is.False);
            Assert.That(settings.Equals(GaugeGazeExperimentSettings.CreateDefault()), Is.True);
        }
    }
}
