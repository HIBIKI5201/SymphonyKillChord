using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Enemy.Boss;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.View.InGame.Enemy;
using System;

namespace KillChord.Runtime.Composition.InGame.Enemy
{
    /// <summary>
    ///     敵Waveの生成と進行を動かすもの（スポナーの振り分け・Wave進行・ミッションとの結合・ボスの出現）をまとめて持つクラスです。
    ///     <para> 破棄すると、作ったものをすべて破棄します。 </para>
    /// </summary>
    public sealed class EnemyWaveRuntime : IDisposable
    {
        /// <summary>
        ///     敵Waveの進行を組み立てます。
        /// </summary>
        /// <param name="enemyWaves"> 今回のプレイで使う敵Waveです。 </param>
        /// <param name="enemyDefinitionRepository"> 個別の敵定義のリポジトリです。 </param>
        /// <param name="waveSpawnerState"> Waveの進行状態です。 </param>
        /// <param name="infantrySpawner"> 歩兵のスポナーです。 </param>
        /// <param name="artillerySpawner"> 砲兵のスポナーです。 </param>
        /// <param name="bossWaveSpawner"> ボスをWaveで出すスポナーです。ボスがいない場合はnullです。破棄はこのクラスが行います。 </param>
        /// <param name="waveTimerView"> Waveのタイマー表示です。 </param>
        /// <param name="missionRuntimeService"> Missionのランタイムサービスです。結合しない場合はnullです。 </param>
        /// <param name="objectiveSequence"> Missionの目標シーケンスです。結合しない場合はnullです。 </param>
        public EnemyWaveRuntime(
            EnemyWaves enemyWaves,
            EnemyDefinitionRepository enemyDefinitionRepository,
            EnemyWaveSpawnerState waveSpawnerState,
            EnemyInfantrySpawner infantrySpawner,
            EnemyArtillerySpawner artillerySpawner,
            BossWaveSpawner bossWaveSpawner,
            EnemyWaveTimerView waveTimerView,
            MissionRuntimeService missionRuntimeService,
            ObjectiveSequenceClearCondition objectiveSequence)
        {
            _bossWaveSpawner = bossWaveSpawner;

            // ミッションで Wave の開始を制御する場合は、自動での Wave 進行を止める。
            bool hasMissionWaveSequence = missionRuntimeService != null && objectiveSequence != null;
            bool isMissionControlledWave = hasMissionWaveSequence
                && objectiveSequence.HasStepWithCondition<WaveStartClearCondition>();

            EnemySpawnerRouter enemySpawner = new EnemySpawnerRouter(
                enemyDefinitionRepository,
                infantrySpawner,
                artillerySpawner,
                bossWaveSpawner);
            SpawnerController = new EnemyWaveSpawnerController(
                enemyWaves,
                waveSpawnerState,
                enemySpawner,
                waveTimerView,
                !isMissionControlledWave);
            waveTimerView.Initialize(SpawnerController);

            if (hasMissionWaveSequence)
            {
                _missionWaveController = new MissionWaveController(
                    missionRuntimeService,
                    objectiveSequence,
                    SpawnerController,
                    waveSpawnerState,
                    waveTimerView);
            }
        }

        /// <summary> Waveの生成と進行を制御するコントローラーです。 </summary>
        public EnemyWaveSpawnerController SpawnerController { get; private set; }

        /// <summary>
        ///     作ったものをすべて破棄します。
        /// </summary>
        public void Dispose()
        {
            _bossWaveSpawner?.Dispose();
            _bossWaveSpawner = null;
            _missionWaveController?.Dispose();
            _missionWaveController = null;
            SpawnerController?.Dispose();
            SpawnerController = null;
        }

        private BossWaveSpawner _bossWaveSpawner;
        private MissionWaveController _missionWaveController;
    }
}
