using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Domain.Persistent.Experiment;
using KillChord.Runtime.InfraStructure.Persistent.Experiment;
using SymphonyFramework.PartituraModule;

namespace KillChord.Runtime.Composition.Persistent.Experiment
{
    /// <summary>
    ///     ゲージ注視の改善案の設定を、プレイの種類に合わせて選ぶクラスです。
    ///     <para> 裏世界のプレイだけが保存した試遊設定を使い、本番のプレイは常に既定の設定を使います。 </para>
    /// </summary>
    public static class GaugeGazeExperimentSettingsLoader
    {
        /// <summary>
        ///     今のプレイで使う設定を読みます。
        /// </summary>
        /// <returns> 裏世界のプレイ中は保存した設定、それ以外は既定の設定です。 </returns>
        public static GaugeGazeExperimentSettings Load()
        {
            // 裏世界のプレイ中だけ保存を止める状態が登録されるため、これで裏世界かを見分ける。
            bool isDebugWorldPlay = Partitura.TryGet(out ISaveSuppression saveSuppression)
                && saveSuppression.IsSaveSuppressed;
            return isDebugWorldPlay
                ? new GaugeGazeExperimentSettingsStore().Load()
                : GaugeGazeExperimentSettings.CreateDefault();
        }
    }
}
