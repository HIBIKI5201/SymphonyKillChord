using KillChord.Runtime.Application.Persistent.Experiment;
using KillChord.Runtime.Domain.Persistent.Experiment;

namespace KillChord.DebugWorld.Experiment
{
    /// <summary>
    ///     裏世界で保存したゲージ注視の改善案の設定を、インゲームへ渡す差し替えです。
    /// </summary>
    public sealed class DebugGaugeGazeExperimentOverride : IGaugeGazeExperimentSettingsOverride
    {
        /// <summary>
        ///     裏世界で保存した設定を読んで、差し替えを作ります。
        /// </summary>
        public DebugGaugeGazeExperimentOverride()
        {
            Settings = new GaugeGazeExperimentSettingsStore().Load();
        }

        /// <inheritdoc/>
        public GaugeGazeExperimentSettings Settings { get; }
    }
}
