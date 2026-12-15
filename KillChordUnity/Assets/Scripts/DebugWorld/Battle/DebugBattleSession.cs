using KillChord.DebugWorld.Experiment;
using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.Persistent.Experiment;
using KillChord.Runtime.Application.Persistent.Savedata;
using SymphonyFramework.PartituraModule;
using System;

namespace KillChord.DebugWorld.Battle
{
    /// <summary>
    ///     裏世界の戦闘設定をServiceLocatorへ登録・解除するクラスです。
    /// </summary>
    public static class DebugBattleSession
    {
        /// <summary>
        ///     戦闘設定を登録し、次のインゲームで敵Waveの差し替え・セーブの停止・試遊設定の差し替えを有効にします。
        /// </summary>
        /// <param name="overrides"> 登録する戦闘設定です。 </param>
        public static void Begin(DebugBattleOverrides overrides)
        {
            if (overrides == null) { throw new ArgumentNullException(nameof(overrides)); }

            End();
            Partitura.Register<IEnemyWavesOverride>(overrides, LifetimeEnum.Persistent);
            Partitura.Register<ISaveSuppression>(overrides, LifetimeEnum.Persistent);
            Partitura.Register<IGaugeGazeExperimentSettingsOverride>(new DebugGaugeGazeExperimentOverride(), LifetimeEnum.Persistent);
        }

        /// <summary>
        ///     ミッションの差し替えを登録し、次のインゲームで別のミッションを遊び、セーブを止め、試遊設定を差し替えます。
        /// </summary>
        /// <param name="overrides"> 登録するミッションの差し替えです。 </param>
        public static void BeginMission(DebugMissionOverrides overrides)
        {
            if (overrides == null) { throw new ArgumentNullException(nameof(overrides)); }

            End();
            Partitura.Register<IMissionDefinitionOverride>(overrides, LifetimeEnum.Persistent);
            Partitura.Register<ISaveSuppression>(overrides, LifetimeEnum.Persistent);
            Partitura.Register<IGaugeGazeExperimentSettingsOverride>(new DebugGaugeGazeExperimentOverride(), LifetimeEnum.Persistent);
        }

        /// <summary>
        ///     登録した戦闘設定を解除し、通常のゲームに戻します。
        /// </summary>
        public static void End()
        {
            if (Partitura.TryGet(out IMissionDefinitionOverride missionOverride)
                && missionOverride is DebugMissionOverrides)
            {
                Partitura.Unregister<IMissionDefinitionOverride>();
            }

            if (Partitura.TryGet(out IEnemyWavesOverride wavesOverride)
                && wavesOverride is DebugBattleOverrides)
            {
                Partitura.Unregister<IEnemyWavesOverride>();
            }

            if (Partitura.TryGet(out IGaugeGazeExperimentSettingsOverride settingsOverride)
                && settingsOverride is DebugGaugeGazeExperimentOverride)
            {
                Partitura.Unregister<IGaugeGazeExperimentSettingsOverride>();
            }

            if (Partitura.TryGet(out ISaveSuppression saveSuppression)
                && saveSuppression is DebugBattleOverrides or DebugMissionOverrides)
            {
                Partitura.Unregister<ISaveSuppression>();
            }
        }
    }
}
