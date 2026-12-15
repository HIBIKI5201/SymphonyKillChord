using KillChord.Runtime.Application.Persistent.Experiment;
using KillChord.Runtime.Domain.Persistent.Experiment;
using SymphonyFramework.PartituraModule;

namespace KillChord.Runtime.Composition.Persistent.Experiment
{
    /// <summary>
    ///     インゲームで使うゲージ注視の改善案の設定を選ぶクラスです。
    ///     <para> 本番の既定値を使い、差し替えが登録されている間だけ差し替えの設定を使います。 </para>
    /// </summary>
    public static class GaugeGazeExperimentSettingsLoader
    {
        /// <summary>
        ///     今のプレイで使う設定を読みます。
        /// </summary>
        /// <returns> 差し替えが登録されていればその設定、無ければ本番の既定値です。 </returns>
        public static GaugeGazeExperimentSettings Load()
        {
            return Partitura.TryGet(out IGaugeGazeExperimentSettingsOverride settingsOverride)
                ? settingsOverride.Settings
                : GaugeGazeExperimentSettings.CreateDefault();
        }
    }
}
