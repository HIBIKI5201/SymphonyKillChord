using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.Result;
using KillChord.Runtime.Adaptor.InGame.Sequence;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.Input;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Composition.InGame.Achievement;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Result;
using KillChord.Runtime.Composition.Persistent.Achievement;
using KillChord.Runtime.Composition.Persistent.Savedata;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.View.InGame.Result;
using KillChord.Runtime.View.InGame.Sequence;
using KillChord.Runtime.View.Persistent.Input;
using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KillChord.Runtime.Composition.InGame.Sequence
{
    /// <summary>
    ///     インゲームシーケンスの構築と進行を担うモジュールです。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Sequence/SequenceInitializationModule")]
    public sealed class SequenceInitializationModule : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(SequenceInitializationModule);

        /// <summary> 実行順です。 </summary>
        public override int Order => 1000;

        /// <summary>
        ///     シーケンス関連ViewとDirectorを解決して公開します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            // 足りない参照を一度に確かめられるよう、途中で止めずに全て取得する。
            bool isResolved = true;
            isResolved &= TryFindSceneView(out _stageSequenceView);
            isResolved &= TryFindSceneView(out _stageSequenceMessageView);
            isResolved &= TryFindSceneView(out _stageStartFadeView);
            isResolved &= TryFindSceneView(out _stageResultView);
            isResolved &= TryFindSceneView(out _inGamePlayDirector);
            isResolved &= TryFindSceneView(out _stageSequenceVoiceView);
            isResolved &= TryFindSceneView(out _stageStartConstraintView);

            // 常駐側の入力とBGMは、シーンを走査せず登録済みのものを使う。
            isResolved &= TryResolveService(out _playerInputView);
            isResolved &= TryResolveService(out _musicPlayer);
            if (!isResolved)
            {
                return false;
            }

            _ambienceSoundView = FindAnyObjectByType<AmbienceSoundView>();

            // 環境音は演出上のオプション要素のため、未設定でもシーケンス全体は起動させる。
            if (_ambienceSoundView == null)
            {
                Debug.LogWarning(
                    $"[{nameof(SequenceInitializationModule)}] {nameof(AmbienceSoundView)} がシーンに見つかりません。開始演出中の環境音は再生されません。",
                    this);
            }

            // 音楽同期はカウントダウンに使う。取得できない場合はカウントダウンせずに再開する。
            MusicSyncController musicSyncController =
                Partitura.TryGet(out MusicSyncModuleContainer musicSyncContainer)
                    ? musicSyncContainer.MusicSyncController
                    : null;
            if (musicSyncController == null)
            {
                Debug.LogWarning($"[{nameof(SequenceInitializationModule)}] {nameof(MusicSyncController)} が見つからないため、ポーズ解除のカウントダウンを行いません。", this);
            }

            PausableClock playClock = new PausableClock();
            _battlePauseModule = new BattlePauseModule(_musicPlayer, playClock, musicSyncController);
            _battlePauseController = new BattlePauseController(_battlePauseModule);

            _container = new SequenceModuleContainer(_battlePauseController, playClock);
            Partitura.Register(_container, LifetimeEnum.Persistent);
            _isRegistered = true;

            return true;
        }

        /// <summary>
        ///     リザルトとミッション終了に結合してシーケンスを開始します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            // 依存するコンテナと、その中身が初期化済みかを確認する。
            StageResultModuleContainer stageResultContainer =
                ServiceLookup.GetOrNull<StageResultModuleContainer>();

            MissionModuleContainer missionContainer =
                ServiceLookup.GetOrNull<MissionModuleContainer>();

            PlayerModuleContainer playerContainer =
                ServiceLookup.GetOrNull<PlayerModuleContainer>();

            if (stageResultContainer == null
                || missionContainer == null
                || playerContainer == null)
            {
                Debug.LogError(
                    $"[{nameof(SequenceInitializationModule)}] 必要なContainerの取得に失敗しました。",
                    this);
                return false;
            }

            if (stageResultContainer.Presenter == null)
            {
                Debug.LogError(
                    $"[{nameof(SequenceInitializationModule)}] {nameof(StageResultModuleContainer.Presenter)} が初期化されていません。",
                    this);
                return false;
            }

            if (stageResultContainer.Controller == null)
            {
                Debug.LogError(
                    $"[{nameof(SequenceInitializationModule)}] {nameof(StageResultModuleContainer.Controller)} が初期化されていません。",
                    this);
                return false;
            }

            if (playerContainer.PlayerView == null)
            {
                Debug.LogError(
                    $"[{nameof(SequenceInitializationModule)}] {nameof(PlayerModuleContainer.PlayerView)} が初期化されていません。",
                    this);
                return false;
            }

            // 演出用の各ビューを初期化する。
            _stageSequenceVoiceView.Initialize(
                playerContainer.PlayerView);

            // クリア演出の始点には、シーンの依存として登録されたメインカメラを使う。
            UnityEngine.Camera mainCamera = ServiceLookup.GetOrNull<SceneDependencyModuleContainer>()?.MainCamera;
            if (mainCamera == null)
            {
                Debug.LogError($"[{nameof(SequenceInitializationModule)}] メインカメラを取得できません。", this);
                return false;
            }

            _stageSequenceView.InitializeClearCamera(playerContainer.PlayerView.transform, mainCamera);

            _stageResultController = stageResultContainer.Controller;


            _stageStartConstraintView.AddConstraintSource(
                playerContainer.PlayerView.transform);

            // ステージの開始から終了までの演出を進めるディレクターを作る。
            _container.SetSequenceDirector(new InGameSequenceDirector(
                _stageSequenceView,
                _stageSequenceVoiceView,
                _stageSequenceMessageView,
                _stageStartFadeView,
                _stageResultView,
                _stageStartConstraintView,
                stageResultContainer.Presenter,
                _visibilityView,
                _inGamePlayDirector,
                _ambienceSoundView));

            // ミッションの進行と選択中のステージを取得する。
            _missionRuntimeService = missionContainer.MissionRuntimeService;
            if (_missionRuntimeService == null)
            {
                Debug.LogError(
                    $"[{nameof(SequenceInitializationModule)}] {nameof(MissionRuntimeService)} が初期化されていません。",
                    this);
                return false;
            }

            _selectedBattleStageState = ServiceLookup.GetOrNull<SelectedBattleStageState>();
            if (_selectedBattleStageState == null)
            {
                Debug.LogError(
                    $"[{nameof(SequenceInitializationModule)}] ステージ選択状態を取得できませんでした。",
                    this);
                return false;
            }

            // セーブと、次のノードへの遷移の予約を用意する。
            _stageProgressSaveDataService =
                new StageProgressSaveDataService(new ManuscriptSaveDataStore());

            // この戦闘のクリア結果IDを発行する。同じ戦闘のクリア保存が重なっても報酬は一度だけ付与される。
            _clearResultId = ClearResultId.Create();

            Partitura.TryGet(out _pendingNodeTransitionState);

            // 実績は無くても戦闘を進められるため、登録が無い場合は記録しない。
            if (Partitura.TryGet(out AchievementModuleContainer achievementContainer))
            {
                _achievementBinding = new AchievementBattleBinding(
                    achievementContainer.Controller,
                    _missionRuntimeService.MissionProgress,
                    playerContainer.PlayerEntity);
            }

            // ポーズ入力とミッションの終了を購読し、ロード完了後にゲームを開始する。
            _playerInputView.OnOptionInput += HandlePauseInput;
            _missionRuntimeService.OnMissionFinished += HandleMissionFinished;
            _inGamePlayDirector.StopGameplay();

            StartAfterLoadingCompleted();
            return true;
        }

        /// <summary>
        ///     登録済みサービスとイベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            // 参照の取得に失敗したまま終了した場合は、購読していない。
            if (_playerInputView != null)
            {
                _playerInputView.OnOptionInput -= HandlePauseInput;
            }

            UnsubscribeLoadingCompleted();

            _container?.SequenceDirector?.Cancel();
            _achievementBinding?.Dispose();
            _achievementBinding = null;

            if (_missionRuntimeService != null)
            {
                _missionRuntimeService.OnMissionFinished -= HandleMissionFinished;
                _missionRuntimeService = null;
            }

            if (_isRegistered)
            {
                Partitura.Unregister<SequenceModuleContainer>();
                _isRegistered = false;
            }

            _battlePauseController?.Dispose();
            _battlePauseController = null;
            _battlePauseModule?.Dispose();
            _battlePauseModule = null;
            _container = null;
            _selectedBattleStageState = null;
            _stageProgressSaveDataService = null;
            _clearResultId = default;
            _pendingNodeTransitionState = null;
            _loadingScreenController = null;
            _stageResultController = null;
            _hasStarted = false;
            _isEnding = false;
        }

        [SerializeField, Tooltip("インゲーム HUD の表示・非表示を切り替えるビュー。")] private InGameHudVisibilityView _visibilityView;

        /// <summary>
        ///     シーンに置かれた必須のコンポーネントを探します。見つからない場合は、型名を付けてログに出します。
        /// </summary>
        /// <typeparam name="T"> 探すコンポーネントの型です。 </typeparam>
        /// <param name="component"> 見つかったコンポーネントです。 </param>
        /// <returns> 見つかった場合はtrue。 </returns>
        private bool TryFindSceneView<T>(out T component) where T : MonoBehaviour
        {
            component = FindAnyObjectByType<T>();
            if (component != null)
            {
                return true;
            }

            Debug.LogError($"[{nameof(SequenceInitializationModule)}] {typeof(T).Name} がシーンに見つかりません。", this);
            return false;
        }

        /// <summary>
        ///     Partituraに登録された必須のコンポーネントを取得します。登録が無い場合は、型名を付けてログに出します。
        /// </summary>
        /// <typeparam name="T"> 取得するコンポーネントの型です。 </typeparam>
        /// <param name="component"> 取得したコンポーネントです。 </param>
        /// <returns> 取得できた場合はtrue。 </returns>
        private bool TryResolveService<T>(out T component) where T : MonoBehaviour
        {
            component = ServiceLookup.GetOrNull<T>();
            if (component != null)
            {
                return true;
            }

            Debug.LogError($"[{nameof(SequenceInitializationModule)}] {typeof(T).Name} が Partitura に登録されていません。", this);
            return false;
        }

        /// <summary>
        ///     ロード画面の終了後にステージ開始シーケンスを開始します。
        /// </summary>
        private void StartAfterLoadingCompleted()
        {
            if (!Partitura.TryGet(out _loadingScreenController)
                || !_loadingScreenController.IsLoading)
            {
                StartStageSequence();
                return;
            }

            _loadingScreenController.OnLoadingCompleted += HandleLoadingCompleted;
            _isWaitingForLoadingCompleted = true;
        }

        /// <summary>
        ///     ロード処理の終了通知を受け取ります。
        /// </summary>
        /// <param name="isSuccess"> ロード処理に成功した場合はtrue。 </param>
        private async void HandleLoadingCompleted(bool isSuccess)
        {
            try
            {
                UnsubscribeLoadingCompleted();

                if (isSuccess)
                {
                    StartStageSequence();
                    return;
                }

                await ReturnToOutGameAfterLoadingFailureAsync();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        ///     ロード失敗時に開始演出を中止してOutGameへ戻ります。
        /// </summary>
        private async Task ReturnToOutGameAfterLoadingFailureAsync()
        {
            if (_isEnding)
            {
                return;
            }

            _isEnding = true;

            _container?.SequenceDirector?.Cancel();
            _inGamePlayDirector.StopGameplay();

            // 不完全なステージ画面を表示しないように、
            // OutGameへの遷移が完了するまで黒画面を維持する。
            _stageStartFadeView.ShowBlackImmediate();

            // 専用出撃の失敗はPersistentが所有し、Sequenceから別の帰還を開始しません。
            if (Partitura.TryGet(out SceneTransitionController transition)
                && transition.HasScenarioBattleSortie)
            {
                transition.StopScenarioBattleInitialization();
                return;
            }

            Debug.LogError(
                $"[{nameof(SequenceInitializationModule)}] ステージロードに失敗したため、OutGameへ戻ります。",
                this);

            try
            {
                bool success =
                    await _stageResultController.CompleteAsync();

                if (success)
                {
                    return;
                }

                // シーン遷移にも失敗した場合は、
                // 黒画面と入力遮断が残らないように解除する。
                _stageStartFadeView.HideImmediate();

                Debug.LogError(
                    $"[{nameof(SequenceInitializationModule)}] ロード失敗後のOutGame遷移にも失敗しました。",
                    this);
            }
            catch (Exception exception)
            {
                _stageStartFadeView.HideImmediate();
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        ///     ロード終了イベントの購読を解除します。
        /// </summary>
        private void UnsubscribeLoadingCompleted()
        {
            if (!_isWaitingForLoadingCompleted
                || _loadingScreenController == null)
            {
                return;
            }

            _loadingScreenController.OnLoadingCompleted -= HandleLoadingCompleted;
            _isWaitingForLoadingCompleted = false;
        }

        /// <summary>
        ///     ステージ開始シーケンスを開始します。
        /// </summary>
        private void StartStageSequence()
        {
            if (_hasStarted
                || _isEnding
                || _container?.SequenceDirector == null)
            {
                return;
            }

            _hasStarted = true;
            _container.SequenceDirector.Start();
        }

        /// <summary>
        ///     ミッション終了に応じてシーケンスを切り替えます。
        /// </summary>
        /// <param name="reason"> 終了理由です。 </param>
        private async void HandleMissionFinished(MissionEndReason reason)
        {
            try
            {
                if (_isEnding || _container?.SequenceDirector == null)
                {
                    return;
                }

                _isEnding = true;

                try
                {
                    switch (reason)
                    {
                        case MissionEndReason.Clear:
                            MissionEvaluationResult evaluationResult =
                                _missionRuntimeService.BuildEvaluationResult();

                            await SaveClearResultAsync(evaluationResult);
                            _achievementBinding?.RecordClear(
                                _selectedBattleStageState.CurrentStageDefinition.IsTutorial);

                            await _container.SequenceDirector.ClearAsync(
                                evaluationResult,
                                destroyCancellationToken);
                            _achievementBinding?.NotifyResultShown();
                            break;

                        case MissionEndReason.Fail:
                            await _container.SequenceDirector.GameOverAsync(
                                destroyCancellationToken);
                            _achievementBinding?.NotifyResultShown();
                            break;
                    }
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
            catch (OperationCanceledException)
            {
                // 中断は正常系として扱う。
            }
            catch (Exception unexpectedException)
            {
                Debug.LogException(unexpectedException);
            }
        }

        /// <summary>
        ///     確定済み評価結果をステージ進行へ保存します。
        /// </summary>
        /// <param name="evaluationResult"> 保存する評価結果です。 </param>
        private async Task SaveClearResultAsync(MissionEvaluationResult evaluationResult)
        {
            // 保存を止める状態が登録されていれば、進捗も報酬も書き込まない。
            if (Partitura.TryGet(out ISaveSuppression saveSuppression)
                && saveSuppression.IsSaveSuppressed)
            {
                return;
            }

            try
            {
                BattleStageDefinition stageDefinition =
                    _selectedBattleStageState.CurrentStageDefinition;

                await _stageProgressSaveDataService.SaveClearAsync(
                    _clearResultId,
                    stageDefinition.StageId,
                    stageDefinition.FirstClearReward,
                    stageDefinition.ClearReward,
                    evaluationResult,
                    stageDefinition.IsTutorial);

                _pendingNodeTransitionState?.MarkCompleted(
                    stageDefinition.StageId);
            }
            catch (Exception exception)
            {
                // 保存に失敗してもリザルトは表示し、ほかのセーブデータと同じ通知で失敗を伝える。
                Debug.LogException(exception, this);
                _ = SaveFailureNotification.ShowAsync(this, destroyCancellationToken);
            }
        }

        /// <summary>
        ///     オプション入力を受け取り、戦闘ポーズを切り替える。
        /// </summary>
        /// <param name="input"> オプション入力。 </param>
        private void HandlePauseInput(InputContext<float> input)
        {
            if (input.Phase != InputActionPhase.Started)
            {
                return;
            }

            // 開始演出(Timeline)の再生中は、プレイヤーがまだ操作を始めていないためポーズを受け付けない。
            if (_container?.SequenceDirector?.IsStartSequencePlaying ?? false)
            {
                return;
            }

            // 戦闘終了後～リザルト表示中もポーズ不可
            if (_container?.SequenceDirector?.IsResultActive ?? false)
            {
                return;
            }

            _battlePauseController?.Toggle();
        }

        private SequenceModuleContainer _container;
        private MissionRuntimeService _missionRuntimeService;
        private StageSequenceView _stageSequenceView;
        private StageSequenceMessageView _stageSequenceMessageView;
        private StageStartFadeView _stageStartFadeView;
        private StageResultView _stageResultView;
        private StageResultController _stageResultController;
        private InGamePlayDirector _inGamePlayDirector;
        private SelectedBattleStageState _selectedBattleStageState;
        private StageProgressSaveDataService _stageProgressSaveDataService;
        private ClearResultId _clearResultId;
        private PendingNodeTransitionState _pendingNodeTransitionState;
        private LoadingScreenController _loadingScreenController;
        private StageSequenceVoiceView _stageSequenceVoiceView;
        private StageStartConstraintView _stageStartConstraintView;
        private MusicPlayer _musicPlayer;
        private AmbienceSoundView _ambienceSoundView;
        private PlayerInputView _playerInputView;
        private BattlePauseModule _battlePauseModule;
        private BattlePauseController _battlePauseController;
        private AchievementBattleBinding _achievementBinding;
        private bool _isWaitingForLoadingCompleted;
        private bool _isRegistered;
        private bool _hasStarted;
        private bool _isEnding;
    }
}
