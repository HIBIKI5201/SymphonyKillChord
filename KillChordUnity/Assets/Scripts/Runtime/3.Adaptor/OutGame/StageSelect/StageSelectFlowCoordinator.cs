using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Adaptor.OutGame.Sortie;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Adaptor.OutGame.StageSelect
{
    /// <summary>
    ///     作戦画面からの出撃と、自動遷移の予約・実行・チュートリアル自動出撃をまとめて進めるクラス。
    ///     画面の表示切替は扱わず、選択状態の更新と出撃要求だけを行う。
    /// </summary>
    public sealed class StageSelectFlowCoordinator
    {
        /// <summary>
        ///     出撃の流れに必要な依存を受け取ります。
        /// </summary>
        /// <param name="stageTree"> ステージツリーです。 </param>
        /// <param name="battleSortieSelectionService"> バトル出撃の選択状態を作るサービスです。 </param>
        /// <param name="outGameSortieController"> 出撃要求を出すコントローラーです。 </param>
        /// <param name="selectedScenarioState"> 選択中シナリオの共有状態です。 </param>
        /// <param name="selectedBattleStageState"> 選択中バトルステージの共有状態です。 </param>
        /// <param name="selectedMissionState"> 選択中ミッションの共有状態です。 </param>
        /// <param name="pendingNodeTransitionState"> 自動遷移の予約状態です。 </param>
        /// <param name="saveData"> チュートリアルの進行段階を読むセーブデータです。 </param>
        /// <param name="currentSceneName"> 作戦画面のシーン名です。出撃後の戻り先になります。 </param>
        /// <param name="isExternallyBlocked"> 画面の初期化前やロード中など、外側の理由で出撃を止めるかを返す関数です。 </param>
        /// <param name="lockPolicy"> 体験版などの範囲制限ポリシーです。不要な場合はnullです。 </param>
        public StageSelectFlowCoordinator(
            StageTree stageTree,
            BattleSortieSelectionService battleSortieSelectionService,
            OutGameSortieController outGameSortieController,
            SelectedScenarioState selectedScenarioState,
            SelectedBattleStageState selectedBattleStageState,
            SelectedMissionState selectedMissionState,
            PendingNodeTransitionState pendingNodeTransitionState,
            SaveData saveData,
            string currentSceneName,
            Func<bool> isExternallyBlocked,
            IStageLockPolicy lockPolicy = null)
        {
            _stageTree = stageTree ?? throw new ArgumentNullException(nameof(stageTree));
            _battleSortieSelectionService = battleSortieSelectionService
                ?? throw new ArgumentNullException(nameof(battleSortieSelectionService));
            _outGameSortieController = outGameSortieController
                ?? throw new ArgumentNullException(nameof(outGameSortieController));
            _selectedScenarioState = selectedScenarioState
                ?? throw new ArgumentNullException(nameof(selectedScenarioState));
            _selectedBattleStageState = selectedBattleStageState
                ?? throw new ArgumentNullException(nameof(selectedBattleStageState));
            _selectedMissionState = selectedMissionState
                ?? throw new ArgumentNullException(nameof(selectedMissionState));
            _pendingNodeTransitionState = pendingNodeTransitionState
                ?? throw new ArgumentNullException(nameof(pendingNodeTransitionState));
            _saveData = saveData;
            _currentSceneName = currentSceneName;
            _isExternallyBlocked = isExternallyBlocked ?? (() => false);
            _lockPolicy = lockPolicy;
        }

        /// <summary>
        ///     出撃要求の処理中か、外側の理由で出撃できない状態かを返します。
        ///     共有の選択状態や予約を変える前に確認します。
        /// </summary>
        /// <returns> 出撃できない場合はtrueです。 </returns>
        public bool IsSortieBlocked()
        {
            return _isSortieRequesting || _isExternallyBlocked();
        }

        /// <summary>
        ///     バトルステージとミッションの選択状態を作ります。
        /// </summary>
        /// <param name="stageDefinition"> 出撃するバトルステージ定義です。 </param>
        /// <returns> 出撃準備に成功した場合はtrueです。 </returns>
        public bool TryPrepareBattleSortie(BattleStageDefinition stageDefinition)
        {
            return _battleSortieSelectionService.TryPrepareBattleSortie(stageDefinition, _currentSceneName);
        }

        /// <summary>
        ///     選択したステージへ出撃します。後続の自動遷移を予約してから、種別に応じた出撃を要求します。
        ///     シナリオでは要求の前に詳細画面を閉じ、要求が通らなかったときは開き直します。
        /// </summary>
        /// <param name="stageDefinition"> 出撃するステージ定義です。 </param>
        /// <param name="detailScreen"> ステージ詳細画面です。 </param>
        /// <param name="hideDetailScreenImmediately"> 詳細画面をすぐに閉じる処理です。 </param>
        /// <param name="cancellationToken"> 画面の終了で止めるトークンです。 </param>
        /// <returns> 出撃要求が受け付けられた場合はtrueです。 </returns>
        public async Task<bool> RequestSortieAsync(
            StageDefinition stageDefinition,
            IStageDetailScreenShowable detailScreen,
            Action hideDetailScreenImmediately,
            CancellationToken cancellationToken)
        {
            if (stageDefinition == null || IsSortieBlocked())
            {
                return false;
            }

            if (_lockPolicy != null && _lockPolicy.IsStageLocked(stageDefinition.StageId))
            {
                UnityEngine.Debug.LogWarning(
                    $"[{nameof(StageSelectFlowCoordinator)}] 範囲制限中のステージへは出撃できません。StageId: {stageDefinition.StageId.Value}");
                return false;
            }

            _isSortieRequesting = true;
            try
            {
                ReserveNodeTransitionChain(stageDefinition);
                if (stageDefinition is BattleStageDefinition battleStageDefinition)
                {
                    _selectedScenarioState.Clear();
                    if (!TryPrepareBattleSortie(battleStageDefinition))
                    {
                        _pendingNodeTransitionState.Clear();
                        return false;
                    }
                }
                else if (stageDefinition is ScenarioStageDefinition scenarioStageDefinition)
                {
                    _selectedBattleStageState.Clear();
                    _selectedMissionState.Clear();
                    _selectedScenarioState.SelectScenario(scenarioStageDefinition);
                }

                bool isScenarioStage = stageDefinition is ScenarioStageDefinition;
                if (isScenarioStage)
                {
                    hideDetailScreenImmediately?.Invoke();
                }

                bool requested;
                try
                {
                    requested = await _outGameSortieController.RequestSortieAsync(
                        stageDefinition.StageType,
                        _currentSceneName,
                        stageDefinition.TargetSceneName,
                        cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    // シーン終了・キャンセル時は詳細画面を復元しない。
                    throw;
                }
                catch
                {
                    RestoreDetailScreenIfNeeded(isScenarioStage, detailScreen, cancellationToken);
                    throw;
                }

                if (!requested)
                {
                    RestoreDetailScreenIfNeeded(isScenarioStage, detailScreen, cancellationToken);
                    _pendingNodeTransitionState.Clear();
                }

                return requested;
            }
            finally
            {
                _isSortieRequesting = false;
            }
        }

        /// <summary>
        ///     ホームへ戻った直後の自動処理を一つだけ実行します。
        ///     予約済みの自動遷移を優先し、無ければ進行段階に応じたチュートリアル戦闘を開始します。
        /// </summary>
        /// <param name="cancellationToken"> 画面の終了で止めるトークンです。 </param>
        /// <returns> いずれかの処理を扱った場合はtrueです。 </returns>
        public async Task<bool> TryRunAutomaticTransitionAsync(CancellationToken cancellationToken)
        {
            if (await TryExecutePendingNodeTransitionAfterReturnAsync(cancellationToken))
            {
                return true;
            }

            return TryStartTutorialSegment();
        }

        private readonly StageTree _stageTree;
        private readonly BattleSortieSelectionService _battleSortieSelectionService;
        private readonly OutGameSortieController _outGameSortieController;
        private readonly SelectedScenarioState _selectedScenarioState;
        private readonly SelectedBattleStageState _selectedBattleStageState;
        private readonly SelectedMissionState _selectedMissionState;
        private readonly PendingNodeTransitionState _pendingNodeTransitionState;
        private readonly SaveData _saveData;
        private readonly string _currentSceneName;
        private readonly Func<bool> _isExternallyBlocked;
        private readonly IStageLockPolicy _lockPolicy;
        private bool _isSortieRequesting;

        /// <summary>
        ///     シナリオ出撃が通らなかったとき、閉じた詳細画面を開き直します。
        /// </summary>
        /// <param name="isScenarioStage"> シナリオへの出撃だった場合はtrueです。 </param>
        /// <param name="detailScreen"> ステージ詳細画面です。 </param>
        /// <param name="cancellationToken"> 画面の終了で止めるトークンです。 </param>
        private static void RestoreDetailScreenIfNeeded(
            bool isScenarioStage,
            IStageDetailScreenShowable detailScreen,
            CancellationToken cancellationToken)
        {
            // 画面が終了した後は、破棄済みの画面へ触らない。
            if (!isScenarioStage || detailScreen == null || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            _ = detailScreen.Show();
        }

        /// <summary>
        ///     現在のステージから連続する自動遷移を予約します。
        /// </summary>
        /// <param name="stageDefinition"> 出撃対象のステージ定義です。 </param>
        private void ReserveNodeTransitionChain(StageDefinition stageDefinition)
        {
            // 予約を消してから、自動遷移の連鎖を先頭から順に予約する。
            _pendingNodeTransitionState.Clear();
            if (stageDefinition == null)
            {
                return;
            }

            HashSet<StageId> visitedStageIds = new();
            StageDefinition currentStageDefinition = stageDefinition;
            while (_stageTree.TryGetAutoAdvanceTarget(
                       currentStageDefinition.StageId,
                       out StageDefinition targetStageDefinition))
            {
                if (_lockPolicy != null && _lockPolicy.IsStageLocked(targetStageDefinition.StageId))
                {
                    break;
                }

                // 同じステージに戻ってきた場合は循環しているため、予約を消して中止する。
                if (!visitedStageIds.Add(currentStageDefinition.StageId))
                {
#if UNITY_EDITOR
                    UnityEngine.Debug.LogError(
                        $"[{nameof(StageSelectFlowCoordinator)}] 自動遷移に循環があります。" +
                        $"StageId: {currentStageDefinition.StageId.Value}");
#endif
                    _pendingNodeTransitionState.Clear();
                    return;
                }

                _pendingNodeTransitionState.Reserve(new PendingNodeTransition(
                    currentStageDefinition.StageId,
                    targetStageDefinition,
                    _currentSceneName));
                currentStageDefinition = targetStageDefinition;
            }
        }

        /// <summary>
        ///     バトルからホームへ戻った後の予約済み自動遷移を実行します。
        /// </summary>
        /// <param name="cancellationToken"> 画面の終了で止めるトークンです。 </param>
        /// <returns> 予約を扱った、または出撃できない状態だった場合はtrueです。 </returns>
        private async Task<bool> TryExecutePendingNodeTransitionAfterReturnAsync(CancellationToken cancellationToken)
        {
            if (IsSortieBlocked()) { return true; }

            _isSortieRequesting = true;
            try
            {
                if (!_pendingNodeTransitionState.HasPending)
                {
                    return false;
                }

                if (!_pendingNodeTransitionState.TryConsumeCompleted(
                        out PendingNodeTransition pendingNodeTransition))
                {
                    _pendingNodeTransitionState.Clear();
                    return true;
                }

                if (!await ExecutePendingNodeTransitionAsync(pendingNodeTransition, cancellationToken))
                {
                    _pendingNodeTransitionState.Clear();
                }

                return true;
            }
            finally
            {
                _isSortieRequesting = false;
            }
        }

        /// <summary>
        ///     保存済みの進行段階に対応する初回チュートリアル区間を開始します。
        /// </summary>
        /// <returns> チュートリアルを扱った、または出撃できない状態だった場合はtrueです。 </returns>
        private bool TryStartTutorialSegment()
        {
            if (IsSortieBlocked()) { return true; }

            if (_saveData == null || _pendingNodeTransitionState.HasPending)
            {
                return false;
            }

            switch (_saveData.Tutorial.Phase)
            {
                case TutorialPhase.OpeningScenarioCompleted:
                    if (!_stageTree.TryGetTutorialNode(out StageNode tutorialNode)
                        || tutorialNode.Definition is not BattleStageDefinition tutorialBattle
                        || !TryPrepareBattleSortie(tutorialBattle))
                    {
                        UnityEngine.Debug.LogError(
                            $"[{nameof(StageSelectFlowCoordinator)}] チュートリアル戦闘を準備できませんでした。");
                        return true;
                    }

                    _selectedScenarioState.Clear();
                    _outGameSortieController.RequestImmediateBattleSortie();
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        ///     予約済み遷移の対象ステージを自動開始します。
        /// </summary>
        /// <param name="pendingNodeTransition"> 実行する予約済み遷移です。 </param>
        /// <param name="cancellationToken"> 画面の終了で止めるトークンです。 </param>
        /// <returns> 開始要求に成功した場合はtrueです。 </returns>
        private async Task<bool> ExecutePendingNodeTransitionAsync(
            PendingNodeTransition pendingNodeTransition,
            CancellationToken cancellationToken)
        {
            if (_lockPolicy != null
                && pendingNodeTransition.TargetStageDefinition != null
                && _lockPolicy.IsStageLocked(pendingNodeTransition.TargetStageDefinition.StageId))
            {
                UnityEngine.Debug.LogWarning(
                    $"[{nameof(StageSelectFlowCoordinator)}] 範囲制限中のステージへの自動遷移をブロックしました。"
                    + $"StageId: {pendingNodeTransition.TargetStageDefinition.StageId.Value}");
                return false;
            }

            if (pendingNodeTransition.TargetStageDefinition
                is BattleStageDefinition battleStageDefinition)
            {
                _selectedScenarioState.Clear();
                if (!_battleSortieSelectionService.TryPrepareBattleSortie(
                        battleStageDefinition,
                        pendingNodeTransition.ReturnSceneName))
                {
                    return false;
                }

                return _outGameSortieController.RequestImmediateBattleSortie();
            }

            if (pendingNodeTransition.TargetStageDefinition
                is ScenarioStageDefinition scenarioStageDefinition)
            {
                _selectedBattleStageState.Clear();
                _selectedMissionState.Clear();
                _selectedScenarioState.SelectScenario(scenarioStageDefinition);
                return await _outGameSortieController.RequestSortieAsync(
                    StageType.Scenario,
                    _currentSceneName,
                    scenarioStageDefinition.TargetSceneName,
                    cancellationToken);
            }

            return false;
        }
    }
}
