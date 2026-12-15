using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace KillChord.Tests.EditMode.Mission
{
    /// <summary>
    ///     ミッションがWaveの開始を制御するときの、敵の補充を検証します。
    /// </summary>
    public sealed class MissionWaveControllerTests
    {
        /// <summary>
        ///     必要撃破数に届く前に敵が全滅したとき、次のWaveを補充することを確認します。
        /// </summary>
        [Test]
        public void WaveCleared_SpawnsNextWaveWhileWaveStepIsNotSatisfied()
        {
            using TestContextSet context = new(new WaveStartClearCondition(CreateKillCondition()));

            context.ClearOneWave();

            Assert.That(context.Spawner.SpawnCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     Waveを出さないステップでは、敵が全滅しても補充しないことを確認します。
        /// </summary>
        [Test]
        public void WaveCleared_DoesNotSpawnInStepWithoutWaveStart()
        {
            using TestContextSet context = new(
                CreateKillCondition(),
                new WaveStartClearCondition(CreateKillCondition()));

            context.ClearOneWave();

            Assert.That(context.Spawner.SpawnCount, Is.Zero);
        }

        /// <summary>
        ///     ミッションのクリア後は、敵が全滅しても補充しないことを確認します。
        /// </summary>
        [Test]
        public void WaveCleared_DoesNotSpawnAfterMissionFinished()
        {
            using TestContextSet context = new(new WaveStartClearCondition(CreateKillCondition()));
            for (int i = 0; i < REQUIRED_KILL_COUNT; i++)
            {
                context.Progress.EnemyKillRecord.RecordKill(_enemyKey);
            }

            // 達成済みのまま進行を評価し、ミッションを終了させる。
            context.Service.OnEnemyWavesCleared();
            Assert.That(context.Progress.IsFinished, Is.True);
            int spawnCount = context.Spawner.SpawnCount;

            context.ClearOneWave();

            Assert.That(context.Spawner.SpawnCount, Is.EqualTo(spawnCount));
        }

        private const int REQUIRED_KILL_COUNT = 5;

        private static readonly EnemyMissionKey _enemyKey = new(1);

        /// <summary>
        ///     敵の撃破数の達成条件を作ります。
        /// </summary>
        /// <returns> 作成した達成条件です。 </returns>
        private static EnemyKillCountClearCondition CreateKillCondition()
        {
            return new EnemyKillCountClearCondition(_enemyKey, REQUIRED_KILL_COUNT, "敵");
        }

        /// <summary>
        ///     検証に使うミッションとWaveの一式です。
        /// </summary>
        private sealed class TestContextSet : IDisposable
        {
            /// <summary>
            ///     指定した達成条件を順に並べたミッションで初期化します。
            /// </summary>
            /// <param name="conditions"> 各ステップの達成条件です。 </param>
            public TestContextSet(params IMissionClearCondition[] conditions)
            {
                List<ObjectiveSequenceStep> steps = new();
                for (int i = 0; i < conditions.Length; i++)
                {
                    steps.Add(new ObjectiveSequenceStep(conditions[i], null, null));
                }

                ObjectiveSequenceClearCondition sequence = new(steps);
                MissionDefinition definition = new(
                    new MissionId(1), "Test", "Test", sequence, null, null, null);
                Progress = new MissionProgress();
                Service = new MissionRuntimeService(
                    definition,
                    Progress,
                    new MissionTimeAdvanceUseCase(),
                    new MissionEnemyKilledUseCase(),
                    new MissionActionPerformedUseCase(),
                    new MissionPlayerDeadUseCase(),
                    new MissionRuleRunner(definition),
                    new MissionEvaluationRunner());

                EnemyWaveDefinition wave = new(
                    new[] { new EnemyWaveDetail(new EnemyDefinitionId(1), 1) }, 30f);
                EnemyWaves waves = new(new[] { wave }, true, 0);
                FakeWaveTimerView timer = new();
                _state = new EnemyWaveSpawnerState();
                _spawnerController = new EnemyWaveSpawnerController(waves, _state, Spawner, timer, false);
                _waveController = new MissionWaveController(
                    Service, sequence, _spawnerController, _state, timer);
            }

            /// <summary> ミッションの進行状況です。 </summary>
            public MissionProgress Progress { get; }

            /// <summary> ミッションのランタイムサービスです。 </summary>
            public MissionRuntimeService Service { get; }

            /// <summary> 生成の呼び出しを数えるスポナーです。 </summary>
            public FakeEnemySpawner Spawner { get; } = new();

            /// <summary>
            ///     敵1体のWaveを出し、倒して死亡演出が終わるまでを再現します。
            /// </summary>
            public void ClearOneWave()
            {
                _state.ReserveEnemySpawns(1);
                _state.AddEnemyCount(1);
                _state.NotifyEnemyDefeated();
                _state.NotifyEnemyRemoved();
            }

            /// <summary>
            ///     イベントの購読を解除します。
            /// </summary>
            public void Dispose()
            {
                _waveController.Dispose();
                _spawnerController.Dispose();
            }

            private readonly EnemyWaveSpawnerState _state;
            private readonly EnemyWaveSpawnerController _spawnerController;
            private readonly MissionWaveController _waveController;
        }

        /// <summary>
        ///     生成の呼び出し回数だけを記録するスポナーです。
        /// </summary>
        private sealed class FakeEnemySpawner : IEnemySpawner
        {
            /// <summary> 生成を呼び出された回数です。 </summary>
            public int SpawnCount { get; private set; }

            /// <inheritdoc />
            public void SpawnEnemy(
                EnemyDefinitionId enemyDefinitionId,
                int amount,
                IReadOnlyList<int> candidateSpawnPointHashes,
                Action callback)
            {
                SpawnCount++;
            }
        }

        /// <summary>
        ///     何もしないWaveタイマーです。
        /// </summary>
        private sealed class FakeWaveTimerView : IEnemyWaveTimerView
        {
            /// <inheritdoc />
            public void SetTimer(float time) { }

            /// <inheritdoc />
            public void StopTimer() { }

            /// <inheritdoc />
            public void SetAutoSpawnSuppressed(bool suppressed) { }
        }
    }
}
