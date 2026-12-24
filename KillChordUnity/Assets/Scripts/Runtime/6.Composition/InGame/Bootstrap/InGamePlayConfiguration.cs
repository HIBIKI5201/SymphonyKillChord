using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.Persistent.Experiment;
using KillChord.Runtime.Domain.Persistent.Experiment;
using SymphonyFramework.PartituraModule;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.Composition.InGame.Bootstrap
{
    /// <summary>
    ///     今回のインゲームのプレイ構成です。
    ///     <para>
    ///         本番の既定値を使うか、裏世界が登録した差し替えを使うかを、インゲームの起動時に一度だけ決めます。
    ///         各初期化モジュールは差し替えを自分で探さず、ここで決めた値だけを使います。
    ///     </para>
    /// </summary>
    [NoAutoStaticsCleanup]
    public sealed partial class InGamePlayConfiguration
    {
        /// <summary>
        ///     プレイ構成を初期化します。
        /// </summary>
        /// <param name="experimentSettings"> ゲージ注視の改善案の設定です。 </param>
        /// <param name="enemyWavesOverride"> 敵Waveの差し替えです。差し替えない場合はnullです。 </param>
        /// <param name="missionOverride"> ミッションの差し替えです。差し替えない場合はnullです。 </param>
        public InGamePlayConfiguration(
            GaugeGazeExperimentSettings experimentSettings,
            IEnemyWavesOverride enemyWavesOverride,
            IMissionDefinitionOverride missionOverride)
        {
            ExperimentSettings = experimentSettings;
            EnemyWavesOverride = enemyWavesOverride;
            MissionOverride = missionOverride;
        }

        /// <summary> 本番の既定値だけを使うプレイ構成です。 </summary>
        public static InGamePlayConfiguration ProductionDefault { get; } = new(
            GaugeGazeExperimentSettings.CreateDefault(),
            null,
            null);

        /// <summary> ゲージ注視の改善案の設定です。 </summary>
        public GaugeGazeExperimentSettings ExperimentSettings { get; }

        /// <summary> 敵Waveの差し替えです。差し替えない場合はnullです。 </summary>
        public IEnemyWavesOverride EnemyWavesOverride { get; }

        /// <summary> ミッションの差し替えです。差し替えない場合はnullです。 </summary>
        public IMissionDefinitionOverride MissionOverride { get; }

        /// <summary>
        ///     今登録されている差し替えから、今回のプレイ構成を決めます。
        ///     <para> インゲームの起動時に、Compositionが一度だけ呼びます。 </para>
        /// </summary>
        /// <returns> 差し替えがあればそれを使い、無い項目は本番の既定値にしたプレイ構成です。 </returns>
        public static InGamePlayConfiguration ResolveCurrent()
        {
            GaugeGazeExperimentSettings experimentSettings =
                Partitura.TryGet(out IGaugeGazeExperimentSettingsOverride settingsOverride)
                && settingsOverride != null
                    ? settingsOverride.Settings
                    : GaugeGazeExperimentSettings.CreateDefault();
            Partitura.TryGet(out IEnemyWavesOverride enemyWavesOverride);
            Partitura.TryGet(out IMissionDefinitionOverride missionOverride);
            return new InGamePlayConfiguration(experimentSettings, enemyWavesOverride, missionOverride);
        }
    }
}
