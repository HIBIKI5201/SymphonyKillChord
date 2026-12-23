using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.Result;
using KillChord.Runtime.Adaptor.InGame.Sequence;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.InGame.UI;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Result;
using KillChord.Runtime.Composition.InGame.Sequence;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Composition.Persistent.Input;
using KillChord.Runtime.Composition.Persistent.Music;
using KillChord.Runtime.View.InGame.UI;
using KillChord.Runtime.View.Persistent.Input;
using KillChord.Runtime.View.Persistent.Localization;
using R3;
using SymphonyFramework.PartituraModule;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem.UI;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     ポーズウィンドウを戦闘ポーズとシーン遷移に結合するクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/UI/PauseWindowInitializer")]
    public sealed class PauseWindowInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(PauseWindowInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 1010;

        /// <summary>
        ///     ポーズ状態とボタン操作を結合してポーズウィンドウを構築します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            if (_isSubscribed)
            {
                return true;
            }

            if (_pauseWindowView == null)
            {
                Debug.LogError($"[{nameof(PauseWindowInitializer)}] {nameof(PauseWindowView)} が設定されていません。", this);
                return false;
            }

            if (!Partitura.TryGet(out SequenceModuleContainer sequenceModuleContainer)
                || sequenceModuleContainer.BattlePauseController == null)
            {
                Debug.LogError($"[{nameof(PauseWindowInitializer)}] {nameof(BattlePauseController)} が見つかりません。", this);
                return false;
            }

            if (!Partitura.TryGet(out StageResultModuleContainer stageResultModuleContainer)
                || stageResultModuleContainer.Controller == null)
            {
                Debug.LogError($"[{nameof(PauseWindowInitializer)}] リスタート用のコントローラーが見つかりません。", this);
                return false;
            }

            SceneTransitionUseCase sceneTransitionUsecase = ServiceLookup.GetOrNull<SceneTransitionUseCase>();
            if (sceneTransitionUsecase == null)
            {
                Debug.LogError($"[{nameof(PauseWindowInitializer)}] {nameof(SceneTransitionUseCase)} が見つかりません。", this);
                return false;
            }

            SelectedBattleStageState selectedBattleStageState = ServiceLookup.GetOrNull<SelectedBattleStageState>();
            if (selectedBattleStageState == null)
            {
                Debug.LogError($"[{nameof(PauseWindowInitializer)}] {nameof(SelectedBattleStageState)} が見つかりません。", this);
                return false;
            }

            // ミッション状態は存在すればクリア対象とするため、取得できない場合もnullで許容する。
            Partitura.TryGet(out SelectedMissionState selectedMissionState);

            _battlePauseController = sequenceModuleContainer.BattlePauseController;
            _stageResultController = stageResultModuleContainer.Controller;
            // 遷移はInGameシーン自身を閉じるため、InGameの破棄では取り消されない常駐シーンの寿命で動かす。
            CancellationToken transitionLifetimeToken =
                Partitura.TryGet(out SceneTransitionController sceneTransitionController)
                    ? sceneTransitionController.PersistentLifetimeToken
                    : default;
            _giveUpTransition = CreateGiveUpTransition(
                sceneTransitionUsecase,
                selectedBattleStageState,
                selectedMissionState,
                transitionLifetimeToken);

            // 文言とミッション欄は、ポーズを開くたびに最新の言語と達成状況で作り直す。
            _pauseWindowViewModel = new PauseWindowViewModel();
            MissionRuntimeService missionRuntimeService =
                Partitura.TryGet(out MissionModuleContainer missionModuleContainer)
                    ? missionModuleContainer.MissionRuntimeService
                    : null;
            _pauseWindowPresenter = new PauseWindowPresenter(
                _pauseWindowViewModel,
                new UiCommonTextProvider(),
                missionRuntimeService);
            _pauseWindowView.Bind(_pauseWindowViewModel);
            if (_missionPanelView != null)
            {
                _missionPanelView.Bind(_pauseWindowViewModel);
            }

            _battlePauseController.OnPaused += HandlePaused;
            _battlePauseController.OnResumed += HandleResumed;
            _battlePauseController.OnResumeCountdownStarted += HandleResumeCountdownStarted;
            _battlePauseController.OnScenarioPauseEnded += HandleScenarioPauseEnded;
            _pauseWindowView.OnRestartRequested += HandleRestartRequested;
            _pauseWindowView.OnGiveUpRequested += HandleGiveUpRequested;
            _pauseWindowView.OnCancelRequested += HandleCancelRequested;
            _pauseWindowView.OnOptionRequested += HandleOptionRequested;
            _isSubscribed = true;

            BindOptionPanel();
            BindGiveUpConfirmDialog();
            BindCountdown();

            _inputMapController = Partitura.TryGet(out InputComposition inputComposition)
                ? inputComposition.GetInputMapController
                : null;
            if (_inputMapController == null)
            {
                Debug.LogWarning($"[{nameof(PauseWindowInitializer)}] シナリオ終了後のポーズ入力復元先を取得できませんでした。", this);
            }

            InputSystemUIInputModule inputModule = null;
            if (Partitura.TryGet(out PlayerInputView inputView))
            {
                inputModule = inputView.GetComponent<InputSystemUIInputModule>();
            }
            _pauseWindowView.BindCancelInput(inputModule);
            if (_optionPanelView != null)
            {
                _optionPanelView.BindCancelInput(inputModule);
            }
            if (_giveUpConfirmDialogView != null)
            {
                _giveUpConfirmDialogView.BindCancelInput(inputModule);
            }
            if (inputModule == null || inputModule.cancel == null || inputModule.cancel.action == null)
            {
                Debug.LogWarning($"[{nameof(PauseWindowInitializer)}] UI取消入力を取得できないため、既存のポーズ操作を使用します。", this);
            }

            return true;
        }

        /// <summary>
        ///     イベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            Unsubscribe();
        }

        /// <summary> 復帰先となるタイトルシーンの名前。 </summary>
        private const string TITLE_SCENE_NAME = "Title";

        [SerializeField, Tooltip("ポーズ中に表示するウィンドウのViewです。")]
        private PauseWindowView _pauseWindowView;

        [SerializeField, Tooltip("ポーズ中にミッションの達成状況を出すViewです。")]
        private PauseMissionPanelView _missionPanelView;

        [SerializeField, Tooltip("オプションボタンで開く、音量と判定調整の設定パネルのViewです。")]
        private PauseOptionPanelView _optionPanelView;

        [SerializeField, Tooltip("「ステージをあきらめる」を押した時に出す確認ダイアログのViewです。")]
        private PauseGiveUpConfirmDialogView _giveUpConfirmDialogView;

        [SerializeField, Tooltip("ポーズ解除までの拍を出すカウントダウンのViewです。")]
        private ResumeCountdownView _countdownView;

        private PauseWindowViewModel _pauseWindowViewModel;
        private PauseWindowPresenter _pauseWindowPresenter;
        private IDisposable _countdownSubscription;

        private BattlePauseController _battlePauseController;
        private UnityInputMapController _inputMapController;
        private StageResultController _stageResultController;
        private IStageGiveUpTransition _giveUpTransition;
        private bool _isSubscribed;
        private bool _isTransitioning;

        /// <summary>
        ///     破棄時にイベント購読を解除します。
        /// </summary>
        private void OnDestroy()
        {
            Unsubscribe();
        }

        /// <summary>
        ///     ポーズ開始時にウィンドウを表示します。
        /// </summary>
        private void HandlePaused()
        {
            if (_isTransitioning)
            {
                return;
            }

            _pauseWindowPresenter.Present();
            _pauseWindowView.Show();
        }

        /// <summary>
        ///     ポーズ解除時にウィンドウを非表示にします。
        /// </summary>
        private void HandleResumed()
        {
            CloseOptionPanel();
            CloseGiveUpConfirmDialog();
            _pauseWindowView.Hide();
        }

        /// <summary>
        ///     カウントダウンの開始時にウィンドウを閉じ、拍の表示だけを残します。
        /// </summary>
        private void HandleResumeCountdownStarted()
        {
            CloseOptionPanel();
            CloseGiveUpConfirmDialog();
            _pauseWindowView.Hide();
        }

        /// <summary>
        ///     オプションボタンで設定パネルを開き、閉じるまでポーズ操作による解除を止めます。
        /// </summary>
        private void HandleOptionRequested()
        {
            if (_optionPanelView == null || _isTransitioning || !_battlePauseController.IsPaused)
            {
                return;
            }

            _battlePauseController.SetResumeLocked(true);
            _pauseWindowView.SetInteractionEnabled(false);
            _optionPanelView.Open();
        }

        /// <summary>
        ///     設定パネルを閉じた後に、ポーズ画面の操作へ戻します。
        /// </summary>
        private void HandleOptionPanelClosed()
        {
            _battlePauseController.SetResumeLocked(false);
            if (_battlePauseController.IsPaused && !_battlePauseController.IsResumeCountingDown && !_isTransitioning)
            {
                _pauseWindowView.SetInteractionEnabled(true);
                _pauseWindowView.SelectOptionButton();
            }
        }

        /// <summary>
        ///     シナリオ終了後も手動ポーズが継続する場合は、戦闘入力を再び停止します。
        /// </summary>
        private void HandleScenarioPauseEnded()
        {
            if (_battlePauseController.IsPaused)
            {
                _inputMapController?.EnableOnly(InputMapNames.COMMON);
            }
        }

        /// <summary>
        ///     遷移中でないポーズ画面の取消要求で、戦闘を再開します。
        /// </summary>
        private void HandleCancelRequested()
        {
            if (!_isTransitioning && _battlePauseController.IsPaused)
            {
                // 拍に合わせたカウントダウンを経て戦闘へ戻す。
                _battlePauseController.RequestResume();
            }
        }

        /// <summary>
        ///     リスタート要求を受け取ってステージを再読み込みします。
        /// </summary>
        private void HandleRestartRequested()
        {
            // シーン遷移の実処理はUsecase側にあるため、ここでは多重実行だけを防ぐ。
            _ = ExecuteTransitionAsync(() => _stageResultController.RetryAsync(), "ステージのリスタート");
        }

        /// <summary>
        ///     あきらめるボタンで確認ダイアログを開き、閉じるまでポーズ操作による解除を止めます。
        /// </summary>
        private void HandleGiveUpRequested()
        {
            if (_isTransitioning || !_battlePauseController.IsPaused)
            {
                return;
            }

            // ダイアログが配置されていない場合は、確認せずにあきらめる。
            if (_giveUpConfirmDialogView == null)
            {
                ExecuteGiveUp();
                return;
            }

            _battlePauseController.SetResumeLocked(true);
            _pauseWindowView.SetInteractionEnabled(false);
            _giveUpConfirmDialogView.Open();
        }

        /// <summary>
        ///     確認ダイアログで決定されたら、注入された戻り先へ遷移します。
        /// </summary>
        private void HandleGiveUpConfirmed()
        {
            _battlePauseController.SetResumeLocked(false);
            ExecuteGiveUp();
        }

        /// <summary>
        ///     確認ダイアログが取り消されたら、ポーズ画面の操作へ戻します。
        /// </summary>
        private void HandleGiveUpCancelled()
        {
            _battlePauseController.SetResumeLocked(false);
            if (_battlePauseController.IsPaused && !_battlePauseController.IsResumeCountingDown && !_isTransitioning)
            {
                _pauseWindowView.SetInteractionEnabled(true);
                _pauseWindowView.SelectGiveUpButton();
            }
        }

        /// <summary>
        ///     ステージをあきらめて、注入された戻り先へ遷移します。
        /// </summary>
        private void ExecuteGiveUp()
        {
            _ = ExecuteTransitionAsync(
                () => _giveUpTransition.GiveUpAsync(gameObject.scene.name),
                "ステージをあきらめる遷移");
        }

        /// <summary>
        ///     ポーズを解除してからシーン遷移を実行します。
        ///     <para>
        ///         ポーズ中は<see cref="Time.timeScale"/>が0でBGMも停止しているため、
        ///         遷移前に必ずポーズを解除して通常状態へ戻す。
        ///     </para>
        /// </summary>
        /// <param name="transition"> 実行するシーン遷移です。 </param>
        /// <param name="operationName"> 失敗時のログに使用する処理名です。 </param>
        private async Task ExecuteTransitionAsync(Func<Task<bool>> transition, string operationName)
        {
            if (_isTransitioning)
            {
                return;
            }

            _isTransitioning = true;
            _pauseWindowView.SetInteractionEnabled(false);

            try
            {
                _battlePauseController.Resume();

                bool isSucceeded = await transition();

                if (!isSucceeded)
                {
                    Debug.LogError($"[{nameof(PauseWindowInitializer)}] {operationName}に失敗しました。", this);
                    RestorePause();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                RestorePause();
            }
        }

        /// <summary>
        ///     シーン遷移に失敗した場合に、ポーズ状態とウィンドウ操作を復帰します。
        /// </summary>
        private void RestorePause()
        {
            _isTransitioning = false;

            // Resume()でウィンドウを閉じているため、ポーズし直して再表示する。
            if (!_battlePauseController.Pause())
            {
                _pauseWindowView.Show();
            }

            _pauseWindowView.RestoreInteraction();
        }

        /// <summary>
        ///     設定パネルを、設定画面と同じ音量・環境設定のViewModelとCommandへ結びつけます。
        /// </summary>
        private void BindOptionPanel()
        {
            if (_optionPanelView == null)
            {
                Debug.LogWarning($"[{nameof(PauseWindowInitializer)}] {nameof(PauseOptionPanelView)} が設定されていないため、オプションを開けません。", this);
                return;
            }

            if (!Partitura.TryGet(out AudioSettingsModuleContainer audioSettingsContainer)
                || !Partitura.TryGet(out EnvironmentSettingsModuleContainer environmentSettingsContainer))
            {
                Debug.LogWarning($"[{nameof(PauseWindowInitializer)}] 音量・環境設定が見つからないため、オプションを開けません。", this);
                _optionPanelView = null;
                return;
            }

            _optionPanelView.Bind(
                _pauseWindowViewModel,
                audioSettingsContainer.ViewModel,
                audioSettingsContainer.Command,
                environmentSettingsContainer.ViewModel,
                environmentSettingsContainer.Command);
            _optionPanelView.OnClosed += HandleOptionPanelClosed;
        }

        /// <summary>
        ///     あきらめる確認ダイアログを、文言のViewModelと決定・取消の処理へ結びつけます。
        /// </summary>
        private void BindGiveUpConfirmDialog()
        {
            if (_giveUpConfirmDialogView == null)
            {
                Debug.LogWarning($"[{nameof(PauseWindowInitializer)}] {nameof(PauseGiveUpConfirmDialogView)} が設定されていないため、確認せずにあきらめます。", this);
                return;
            }

            _giveUpConfirmDialogView.Bind(_pauseWindowViewModel);
            _giveUpConfirmDialogView.CloseWithoutNotify();
            _giveUpConfirmDialogView.OnConfirmed += HandleGiveUpConfirmed;
            _giveUpConfirmDialogView.OnCancelled += HandleGiveUpCancelled;
        }

        /// <summary>
        ///     あきらめたときの遷移を、選択中のステージに応じて1つだけ作ります。
        ///     <para>
        ///         チュートリアルバトルではタイトルへ、それ以降のステージではホームへ戻ります。
        ///         ステージが選択されていない場合(エディターでの直起動など)は、戻るホームが分からないためタイトルへ戻ります。
        ///         戻り先の違いはここで注入する実装だけで表し、ポーズ画面の処理には分岐を持たせません。
        ///     </para>
        /// </summary>
        /// <returns> あきらめたときの遷移。 </returns>
        private static IStageGiveUpTransition CreateGiveUpTransition(
            SceneTransitionUseCase sceneTransitionUsecase,
            SelectedBattleStageState selectedBattleStageState,
            SelectedMissionState selectedMissionState,
            CancellationToken transitionLifetimeToken)
        {
            bool returnsToTitle = !selectedBattleStageState.HasSelectedBattleStage
                || selectedBattleStageState.CurrentStageDefinition.IsTutorial;
            if (returnsToTitle)
            {
                return new ReturnToTitleController(
                    sceneTransitionUsecase,
                    selectedBattleStageState,
                    selectedMissionState,
                    TITLE_SCENE_NAME,
                    transitionLifetimeToken);
            }

            return new ReturnToHomeController(
                sceneTransitionUsecase,
                selectedBattleStageState,
                selectedMissionState,
                transitionLifetimeToken);
        }

        /// <summary>
        ///     ポーズ解除までの残り拍数を、カウントダウンの表示へ結びつけます。
        /// </summary>
        private void BindCountdown()
        {
            if (_countdownView == null)
            {
                Debug.LogWarning($"[{nameof(PauseWindowInitializer)}] {nameof(ResumeCountdownView)} が設定されていないため、カウントダウンを表示しません。", this);
                return;
            }

            if (!Partitura.TryGet(out MusicSyncModuleContainer musicSyncContainer)
                || musicSyncContainer.MusicSyncController == null)
            {
                Debug.LogWarning($"[{nameof(PauseWindowInitializer)}] {nameof(MusicSyncController)} が見つからないため、カウントダウンを表示しません。", this);
                return;
            }

            _countdownSubscription = musicSyncContainer.MusicSyncController.ResumeRemainingBeatCount
                .Subscribe(_countdownView.SetRemainingBeatCount);
        }

        /// <summary>
        ///     開いている設定パネルを閉じます。
        /// </summary>
        private void CloseOptionPanel()
        {
            if (_optionPanelView != null && _optionPanelView.IsOpen)
            {
                _optionPanelView.Close();
            }
        }

        /// <summary>
        ///     開いているあきらめる確認ダイアログを、通知を出さずに閉じます。
        /// </summary>
        private void CloseGiveUpConfirmDialog()
        {
            if (_giveUpConfirmDialogView != null && _giveUpConfirmDialogView.IsOpen)
            {
                _giveUpConfirmDialogView.CloseWithoutNotify();
            }
        }

        /// <summary>
        ///     イベント購読を解除します。
        /// </summary>
        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            _battlePauseController.OnPaused -= HandlePaused;
            _battlePauseController.OnResumed -= HandleResumed;
            _battlePauseController.OnResumeCountdownStarted -= HandleResumeCountdownStarted;
            _battlePauseController.OnScenarioPauseEnded -= HandleScenarioPauseEnded;
            _pauseWindowView.OnRestartRequested -= HandleRestartRequested;
            _pauseWindowView.OnGiveUpRequested -= HandleGiveUpRequested;
            _pauseWindowView.OnCancelRequested -= HandleCancelRequested;
            _pauseWindowView.OnOptionRequested -= HandleOptionRequested;
            _pauseWindowView.UnbindCancelInput();
            _pauseWindowView.Unbind();
            if (_missionPanelView != null)
            {
                _missionPanelView.Unbind();
            }

            if (_optionPanelView != null)
            {
                _optionPanelView.OnClosed -= HandleOptionPanelClosed;
                _optionPanelView.UnbindCancelInput();
                _optionPanelView.Unbind();
            }

            if (_giveUpConfirmDialogView != null)
            {
                _giveUpConfirmDialogView.OnConfirmed -= HandleGiveUpConfirmed;
                _giveUpConfirmDialogView.OnCancelled -= HandleGiveUpCancelled;
                _giveUpConfirmDialogView.UnbindCancelInput();
                _giveUpConfirmDialogView.Unbind();
            }

            _countdownSubscription?.Dispose();
            _countdownSubscription = null;
            _pauseWindowViewModel?.Dispose();
            _pauseWindowViewModel = null;
            _pauseWindowPresenter = null;
            _inputMapController = null;
            _isSubscribed = false;
        }
    }
}
