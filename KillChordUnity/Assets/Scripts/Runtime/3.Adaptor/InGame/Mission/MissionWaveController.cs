using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     Missionと敵Waveの開始・全滅通知を仲介するControllerです。
    /// </summary>
    public sealed class MissionWaveController : IDisposable
    {
        /// <summary>
        ///     Missionへ敵Waveの開始制御と全滅通知を結合します。
        /// </summary>
        /// <param name="missionRuntimeService"> Missionのランタイムサービスです。 </param>
        /// <param name="objectiveSequence"> Missionの目標シーケンスです。 </param>
        /// <param name="waveSpawnerController"> 敵Wave生成Controllerです。 </param>
        /// <param name="waveSpawnerState"> 敵Waveの進行状態です。 </param>
        /// <param name="waveTimerView"> 敵Waveタイマーの抽象です。 </param>
        public MissionWaveController(
            MissionRuntimeService missionRuntimeService,
            ObjectiveSequenceClearCondition objectiveSequence,
            EnemyWaveSpawnerController waveSpawnerController,
            EnemyWaveSpawnerState waveSpawnerState,
            IEnemyWaveTimerView waveTimerView)
        {
            _missionRuntimeService = missionRuntimeService
                ?? throw new ArgumentNullException(nameof(missionRuntimeService));
            _objectiveSequence = objectiveSequence
                ?? throw new ArgumentNullException(nameof(objectiveSequence));
            _waveSpawnerController = waveSpawnerController
                ?? throw new ArgumentNullException(nameof(waveSpawnerController));
            _waveSpawnerState = waveSpawnerState
                ?? throw new ArgumentNullException(nameof(waveSpawnerState));
            _waveTimerView = waveTimerView
                ?? throw new ArgumentNullException(nameof(waveTimerView));

            _controlsWaveStart = _objectiveSequence.HasStepWithCondition<WaveStartClearCondition>();
            if (_controlsWaveStart)
            {
                _waveTimerView.SetAutoSpawnSuppressed(true);
                _missionRuntimeService.OnObjectiveStepChanged += HandleObjectiveStepChanged;
                _waveSpawnerState.OnWaveCleared += HandleWaveCleared;
            }

            _waveSpawnerState.OnWaveAllCleared += HandleAllEnemyWavesCleared;
        }

        /// <summary>
        ///     Mission・Waveイベントの購読とWave自動生成の抑制を解除します。
        /// </summary>
        public void Dispose()
        {
            _waveSpawnerState.OnWaveAllCleared -= HandleAllEnemyWavesCleared;
            if (_controlsWaveStart)
            {
                _missionRuntimeService.OnObjectiveStepChanged -= HandleObjectiveStepChanged;
                _waveSpawnerState.OnWaveCleared -= HandleWaveCleared;
                _waveTimerView.SetAutoSpawnSuppressed(false);
            }
        }

        private readonly MissionRuntimeService _missionRuntimeService;
        private readonly ObjectiveSequenceClearCondition _objectiveSequence;
        private readonly EnemyWaveSpawnerController _waveSpawnerController;
        private readonly EnemyWaveSpawnerState _waveSpawnerState;
        private readonly IEnemyWaveTimerView _waveTimerView;
        private readonly bool _controlsWaveStart;

        /// <summary>
        ///     すべての敵Waveの撃破完了をMissionへ伝えます。
        /// </summary>
        private void HandleAllEnemyWavesCleared()
        {
            _missionRuntimeService.OnEnemyWavesCleared();
        }

        /// <summary>
        ///     Waveステップの開始時に次の敵Waveを生成します。
        /// </summary>
        /// <param name="stepIndex"> 開始した目標ステップのIndexです。 </param>
        private void HandleObjectiveStepChanged(int stepIndex)
        {
            if (!IsWaveStep(stepIndex))
            {
                return;
            }

            _waveSpawnerController.SpawnNextWave();
        }

        /// <summary>
        ///     Waveステップを達成する前に敵が全滅したときは、次の敵Waveを補充します。
        ///     1回のWaveの敵数が必要撃破数に足りなくても、ステップを達成できるようにします。
        /// </summary>
        private void HandleWaveCleared()
        {
            MissionProgress progress = _missionRuntimeService.MissionProgress;
            if (progress.IsFinished || !IsWaveStep(progress.ObjectiveStepIndex))
            {
                return;
            }

            _waveSpawnerController.SpawnNextWave();
        }

        /// <summary>
        ///     敵Waveを出す目標ステップかどうかを判定します。
        /// </summary>
        /// <param name="stepIndex"> 判定する目標ステップのIndexです。 </param>
        /// <returns> 敵Waveを出すステップの場合はtrueです。 </returns>
        private bool IsWaveStep(int stepIndex)
        {
            ObjectiveSequenceStep step = _objectiveSequence.GetStep(stepIndex);
            return step != null && ClearConditionChain.Contains<WaveStartClearCondition>(step.Condition);
        }
    }
}
