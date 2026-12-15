using KillChord.Runtime.Domain.Persistent.Experiment;

namespace KillChord.Runtime.Application.Persistent.Experiment
{
    /// <summary>
    ///     本番の既定値の代わりに使う、ゲージ注視の改善案の設定を渡す契約です。
    ///     <para> ServiceLocatorに登録されている間だけ、インゲームの設定を差し替えます。 </para>
    /// </summary>
    public interface IGaugeGazeExperimentSettingsOverride
    {
        /// <summary> 差し替えに使う設定です。 </summary>
        GaugeGazeExperimentSettings Settings { get; }
    }
}
