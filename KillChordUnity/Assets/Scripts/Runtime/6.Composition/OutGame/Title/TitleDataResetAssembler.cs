using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.Title;
using KillChord.Runtime.Adaptor.Persistent.Session;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.View.OutGame.Title;
using KillChord.Runtime.View.Persistent.Load;
using SymphonyFramework.PartituraModule;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace KillChord.Runtime.Composition.OutGame.Title
{
    /// <summary>
    ///     タイトルシーンのセーブデータリセットと、開始遷移先・初回チュートリアルルートの決定を担うクラス。
    /// </summary>
    internal sealed class TitleDataResetAssembler
    {
        private readonly UnityEngine.Object _logContext;
        private readonly TitleSaveRecoveryAssembler _saveRecoveryAssembler;

        /// <summary>
        ///     ログ出力先のコンテキストと、セーブデータ復旧処理を受け取って初期化する。
        /// </summary>
        /// <param name="logContext"> ログ出力に使う Unity オブジェクトです。 </param>
        /// <param name="saveRecoveryAssembler"> セーブデータのロード・初期スキル補完を担うアセンブラです。 </param>
        public TitleDataResetAssembler(UnityEngine.Object logContext, TitleSaveRecoveryAssembler saveRecoveryAssembler)
        {
            _logContext = logContext;
            _saveRecoveryAssembler = saveRecoveryAssembler;
        }

        /// <summary>
        ///     セーブデータを削除し、初期状態から開始遷移先を決め直します。
        ///     <para> リセット後の遷移先を決められない場合は、リセット前の状態への復旧を試みます。 </para>
        /// </summary>
        /// <param name="destroyCancellationToken"> このモジュールの破棄で止まるキャンセルトークンです。 </param>
        /// <param name="lifetimeToken"> 初期化中断の破棄でも止まるキャンセルトークンです。 </param>
        /// <param name="preservedAudioSettings"> リセット前に保持した音量設定です。 </param>
        /// <param name="preservedEnvironmentSettings"> リセット前に保持した環境設定です。 </param>
        /// <param name="eventNotificationView"> リセット完了通知の表示先です。 </param>
        /// <param name="loadedSaveData"> リセット開始時点でロード済みのセーブデータです。 </param>
        /// <param name="titleSceneView"> 開始遷移先の反映先となるタイトル画面 View です。 </param>
        /// <param name="titleStartController"> 開始操作の遷移先を保持するコントローラーです。 </param>
        /// <param name="targetSceneName"> 通常時の遷移先シーン名です。 </param>
        /// <param name="loadedStageTreeAsset"> 初回シナリオの取得元となるステージツリーアセットです。 </param>
        /// <param name="loadedEnemyWaveDefinitionRepository"> ステージツリーの構築に使う敵Wave定義リポジトリです。 </param>
        /// <returns> リセット後のセーブデータと、開始操作を再開できるかを表す結果です。 </returns>
        public async ValueTask<TitleDataResetResult> ExecuteResetAsync(
            CancellationToken destroyCancellationToken,
            CancellationToken lifetimeToken,
            AudioSettingsData preservedAudioSettings,
            EnvironmentSettingsData preservedEnvironmentSettings,
            EventNotificationView eventNotificationView,
            SaveData loadedSaveData,
            TitleSceneView titleSceneView,
            TitleStartController titleStartController,
            string targetSceneName,
            StageTreeAsset loadedStageTreeAsset,
            EnemyWaveDefinitionRepository loadedEnemyWaveDefinitionRepository)
        {
            bool canResumeInteraction = false;
            bool resetSucceeded = false;

            try
            {
                await SaveDataManuscript.DeleteAsync();
                lifetimeToken.ThrowIfCancellationRequested();

                // セーブデータを消したら、前回のプレイの途中からは再開しない。
                if (Partitura.TryGet(out IPlaySessionResumeProvider resumeProvider))
                {
                    resumeProvider.DiscardResume();
                }

                // セーブデータをロードして、初期状態に戻す。
                loadedSaveData = await _saveRecoveryAssembler.LoadSaveDataAsync(destroyCancellationToken);
                lifetimeToken.ThrowIfCancellationRequested();
                if (loadedSaveData == null)
                {
                    Debug.LogError(
                        $"[{nameof(TitleDataResetAssembler)}] リセット後のセーブデータをロードできませんでした。",
                        _logContext);
                }
                else
                {
                    bool initialSkillLoadoutApplied = await _saveRecoveryAssembler.ApplyInitialSkillLoadoutAsync(loadedSaveData);
                    lifetimeToken.ThrowIfCancellationRequested();
                    if (initialSkillLoadoutApplied)
                    {
                        canResumeInteraction = ApplyStartDestination(
                            titleSceneView,
                            loadedSaveData,
                            titleStartController,
                            targetSceneName,
                            loadedStageTreeAsset,
                            loadedEnemyWaveDefinitionRepository);
                        resetSucceeded = canResumeInteraction;
                        if (!canResumeInteraction)
                        {
                            Debug.LogError(
                                $"[{nameof(TitleDataResetAssembler)}] リセット後の遷移先を設定できませんでした。",
                                _logContext);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (lifetimeToken.IsCancellationRequested)
            {
                // タイトル終了後は初期データの表示反映や成功通知へ進みません。
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, _logContext);
            }
            finally
            {
                try
                {
                    lifetimeToken.ThrowIfCancellationRequested();
                    if (!canResumeInteraction)
                    {
                        TitleDataResetResult recovery = await TryRecoverStartDestinationAsync(
                            destroyCancellationToken,
                            titleSceneView,
                            titleStartController,
                            targetSceneName,
                            loadedStageTreeAsset,
                            loadedEnemyWaveDefinitionRepository);
                        loadedSaveData = recovery.LoadedSaveData;
                        canResumeInteraction = recovery.IsSuccess;
                    }

                    if (canResumeInteraction)
                    {
                        await _saveRecoveryAssembler.ApplyPreservedSettingsAsync(
                            loadedSaveData, preservedAudioSettings, preservedEnvironmentSettings);
                    }

                    lifetimeToken.ThrowIfCancellationRequested();
                    if (resetSucceeded)
                    {
                        await eventNotificationView.ShowAsync("ui.notification.save_reset", lifetimeToken);
                    }
                }
                catch (OperationCanceledException) when (lifetimeToken.IsCancellationRequested)
                {
                    // タイトル終了による取消しでは通知後の操作再開を行いません。
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, _logContext);
                }
            }

            return new TitleDataResetResult(loadedSaveData, canResumeInteraction);
        }

        /// <summary>
        ///     途中復帰先とチュートリアル進行状態に応じてタイトルからの遷移先を設定します。
        /// </summary>
        /// <param name="titleSceneView"> 開始遷移先の反映先となるタイトル画面 View です。 </param>
        /// <param name="loadedSaveData"> 判定に使うロード済みのセーブデータです。 </param>
        /// <param name="titleStartController"> 開始操作の遷移先を保持するコントローラーです。 </param>
        /// <param name="targetSceneName"> 通常時の遷移先シーン名です。 </param>
        /// <param name="loadedStageTreeAsset"> 初回シナリオの取得元となるステージツリーアセットです。 </param>
        /// <param name="loadedEnemyWaveDefinitionRepository"> ステージツリーの構築に使う敵Wave定義リポジトリです。 </param>
        /// <returns> 遷移先を設定できた場合はtrueです。 </returns>
        public bool ApplyStartDestination(
            TitleSceneView titleSceneView,
            SaveData loadedSaveData,
            TitleStartController titleStartController,
            string targetSceneName,
            StageTreeAsset loadedStageTreeAsset,
            EnemyWaveDefinitionRepository loadedEnemyWaveDefinitionRepository)
        {
            if (titleSceneView == null || loadedSaveData == null || titleStartController == null)
            {
                return false;
            }

            // 前回シナリオパート・バトルパートにいた場合は、そのステージの開始地点へ進む。
            // 再開に必要な選択状態は用意済みのため、ここでは消さない。
            if (Partitura.TryGet(out IPlaySessionResumeProvider resumeProvider)
                && resumeProvider.TryGetResumeDestination(out string resumeSceneName, out bool isResumeKeepLoading))
            {
                titleSceneView.SetTargetSceneName(resumeSceneName);
                titleStartController.SetKeepLoadingOnStart(isResumeKeepLoading);
                return true;
            }

            titleStartController.SetKeepLoadingOnStart(false);

            // チュートリアルを始めている場合は、通常の遷移先へ進む。

            if (loadedSaveData.Tutorial.Phase != TutorialPhase.NotStarted)
            {
                if (Partitura.TryGet(out SelectedScenarioState existingScenarioState))
                {
                    existingScenarioState.Clear();
                }

                // 初回ルートの予約が残っていても、OutGame へ持ち込まない。
                if (Partitura.TryGet(out PendingNodeTransitionState existingPendingState))
                {
                    existingPendingState.Clear();
                }

                titleSceneView.SetTargetSceneName(targetSceneName);
                return true;
            }

            // 初回はチュートリアルのシナリオを遷移先にする。
            if (!TryGetOpeningScenario(
                    loadedStageTreeAsset,
                    loadedEnemyWaveDefinitionRepository,
                    out ScenarioStageDefinition openingScenario,
                    out StageTree stageTree))
            {
                Debug.LogError(
                    $"[{nameof(TitleDataResetAssembler)}] 起点となるチュートリアルシナリオがありません。",
                    _logContext);
                return false;
            }

            SelectedScenarioState selectedScenarioState = ServiceLookup.GetOrNull<SelectedScenarioState>();
            if (selectedScenarioState == null)
            {
                selectedScenarioState = new SelectedScenarioState();
                if (!Partitura.Register(selectedScenarioState, LifetimeEnum.Persistent))
                {
                    Debug.LogError(
                        $"[{nameof(TitleDataResetAssembler)}] {nameof(SelectedScenarioState)} を登録できませんでした。",
                        _logContext);
                    return false;
                }
            }

            selectedScenarioState.SelectOpeningTutorialScenario(openingScenario);
            ReserveOpeningTutorialBattle(stageTree, openingScenario, targetSceneName);
            titleSceneView.SetTargetSceneName(openingScenario.TargetSceneName);
            return true;
        }

        /// <summary>
        ///     リセット失敗後にセーブデータと開始遷移先を復旧します。
        /// </summary>
        /// <param name="destroyCancellationToken"> このモジュールの破棄で止まるキャンセルトークンです。 </param>
        /// <param name="titleSceneView"> 開始遷移先の反映先となるタイトル画面 View です。 </param>
        /// <param name="titleStartController"> 開始操作の遷移先を保持するコントローラーです。 </param>
        /// <param name="targetSceneName"> 通常時の遷移先シーン名です。 </param>
        /// <param name="loadedStageTreeAsset"> 初回シナリオの取得元となるステージツリーアセットです。 </param>
        /// <param name="loadedEnemyWaveDefinitionRepository"> ステージツリーの構築に使う敵Wave定義リポジトリです。 </param>
        /// <returns> 復旧後のセーブデータと、開始操作を安全に再開できるかを表す結果です。 </returns>
        private async ValueTask<TitleDataResetResult> TryRecoverStartDestinationAsync(
            CancellationToken destroyCancellationToken,
            TitleSceneView titleSceneView,
            TitleStartController titleStartController,
            string targetSceneName,
            StageTreeAsset loadedStageTreeAsset,
            EnemyWaveDefinitionRepository loadedEnemyWaveDefinitionRepository)
        {
            SaveData loadedSaveData = await _saveRecoveryAssembler.LoadSaveDataAsync(destroyCancellationToken);
            if (loadedSaveData != null
                && await _saveRecoveryAssembler.ApplyInitialSkillLoadoutAsync(loadedSaveData)
                && ApplyStartDestination(
                    titleSceneView,
                    loadedSaveData,
                    titleStartController,
                    targetSceneName,
                    loadedStageTreeAsset,
                    loadedEnemyWaveDefinitionRepository))
            {
                return new TitleDataResetResult(loadedSaveData, true);
            }

            Debug.LogError(
                $"[{nameof(TitleDataResetAssembler)}] 開始遷移先を復旧できないため、タイトル操作を停止します。",
                _logContext);
            return new TitleDataResetResult(loadedSaveData, false);
        }

        /// <summary>
        ///     初回シナリオの完了後に、OutGame を経由せずチュートリアル戦闘へ進むよう予約します。
        ///     <para> 予約できない場合は、従来どおり OutGame へ戻ってからチュートリアル戦闘を始めます。 </para>
        /// </summary>
        /// <param name="stageTree"> 初回シナリオを取得したステージツリーです。 </param>
        /// <param name="openingScenario"> 初回シナリオです。 </param>
        /// <param name="targetSceneName"> 予約できない場合に戻る OutGame のシーン名です。 </param>
        private void ReserveOpeningTutorialBattle(StageTree stageTree, ScenarioStageDefinition openingScenario, string targetSceneName)
        {
            if (!Partitura.TryGet(out PendingNodeTransitionState pendingState))
            {
                pendingState = new PendingNodeTransitionState();
                if (!Partitura.Register(pendingState, LifetimeEnum.Persistent))
                {
                    Debug.LogWarning(
                        $"[{nameof(TitleDataResetAssembler)}] {nameof(PendingNodeTransitionState)} を登録できないため、チュートリアル戦闘は OutGame から開始します。",
                        _logContext);
                    return;
                }
            }

            if (!OpeningTutorialRoute.TryReserveTutorialBattle(stageTree, openingScenario, pendingState, targetSceneName))
            {
                Debug.LogWarning(
                    $"[{nameof(TitleDataResetAssembler)}] チュートリアル戦闘を予約できないため、OutGame から開始します。",
                    _logContext);
            }
        }

        /// <summary>
        ///     選択中のゲームデータから前提ノードを持たない最初のシナリオを取得します。
        /// </summary>
        /// <param name="loadedStageTreeAsset"> 取得元のステージツリーアセットです。 </param>
        /// <param name="loadedEnemyWaveDefinitionRepository"> ステージツリーの構築に使う敵Wave定義リポジトリです。 </param>
        /// <param name="scenarioStageDefinition"> 取得したシナリオステージです。 </param>
        /// <param name="stageTree"> 取得に使ったステージツリーです。 </param>
        /// <returns> 対象を取得できた場合はtrueです。 </returns>
        private bool TryGetOpeningScenario(
            StageTreeAsset loadedStageTreeAsset,
            EnemyWaveDefinitionRepository loadedEnemyWaveDefinitionRepository,
            out ScenarioStageDefinition scenarioStageDefinition,
            out StageTree stageTree)
        {
            scenarioStageDefinition = null;
            stageTree = null;
            if (loadedStageTreeAsset == null || loadedEnemyWaveDefinitionRepository == null)
            {
                return false;
            }

            stageTree = loadedStageTreeAsset.Create(loadedEnemyWaveDefinitionRepository);
            for (int i = 0; i < stageTree.Nodes.Count; i++)
            {
                StageNode node = stageTree.Nodes[i];
                if (node.Definition is ScenarioStageDefinition candidate
                    && stageTree.GetPreviousIds(node.Id).Count == 0)
                {
                    scenarioStageDefinition = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     セーブデータリセット・復旧処理の結果を表す構造体。
        /// </summary>
        internal readonly struct TitleDataResetResult
        {
            /// <summary>
            ///     処理後のロード済みセーブデータと、成否を受け取って初期化する。
            /// </summary>
            /// <param name="loadedSaveData"> 処理後のロード済みセーブデータです。 </param>
            /// <param name="isSuccess"> 開始操作を安全に再開できる場合はtrueです。 </param>
            public TitleDataResetResult(SaveData loadedSaveData, bool isSuccess)
            {
                LoadedSaveData = loadedSaveData;
                IsSuccess = isSuccess;
            }

            /// <summary> 処理後のロード済みセーブデータです。 </summary>
            public SaveData LoadedSaveData { get; }

            /// <summary> 開始操作を安全に再開できる場合はtrueです。 </summary>
            public bool IsSuccess { get; }
        }
    }
}
