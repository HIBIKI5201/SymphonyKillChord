using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.Result;
using KillChord.Runtime.Adaptor.InGame.Sequence;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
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

            SequenceModuleContainer sequenceModuleContainer = ServiceLookup.GetOrNull<SequenceModuleContainer>();
            if (sequenceModuleContainer?.BattlePauseController == null)
            {
                Debug.LogError($"[{nameof(PauseWindowInitializer)}] {nameof(BattlePauseController)} が見つかりません。", this);
                return false;
            }

            StageResultModuleContainer stageResultModuleContainer = ServiceLookup.GetOrNull<StageResultModuleContainer>();
            if (stageResultModuleContainer?.Controller == null)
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
            _giveUpTransition = PauseGiveUpAssembler.CreateTransition(
                sceneTransitionUsecase,
                selectedBattleStageState,
                selectedMissionState,
                transitionLifetimeToken);

            _transitionExecutor = new PauseTransitionExecutor(_pauseWindowView, _battlePauseController, this);
            _content = new PauseContentAssembler(_pauseWindowView, _missionPanelView);
            _content.Build(
                new UiCommonTextProvider(),
                Partitura.TryGet(out MissionModuleContainer missionModuleContainer)
                    ? missionModuleContainer.MissionRuntimeService
                    : null);

            _battlePauseController.OnPaused += HandlePaused;
            _battlePauseController.OnResumed += HandleResumed;
            _battlePauseController.OnResumeCountdownStarted += HandleResumed;
            _battlePauseController.OnScenarioPauseEnded += HandleScenarioPauseEnded;
            _pauseWindowView.OnRestartRequested += HandleRestartRequested;
            _pauseWindowView.OnCancelRequested += HandleCancelRequested;
            _isSubscribed = true;

            BuildOptionPanel();
            BuildGiveUp();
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
            _optionPanel?.BindCancelInput(inputModule);
            _giveUp.BindCancelInput(inputModule);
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

        private IDisposable _countdownSubscription;

        private BattlePauseController _battlePauseController;
        private UnityInputMapController _inputMapController;
        private StageResultController _stageResultController;
        private IStageGiveUpTransition _giveUpTransition;
        private PauseTransitionExecutor _transitionExecutor;
        private PauseContentAssembler _content;
        private PauseOptionPanelAssembler _optionPanel;
        private PauseGiveUpAssembler _giveUp;
        private bool _isSubscribed;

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
            if (_transitionExecutor.IsTransitioning)
            {
                return;
            }

            _content.Present();
            _pauseWindowView.Show();
        }

        /// <summary>
        ///     ポーズ解除時とカウントダウンの開始時に、ウィンドウを閉じます。
        /// </summary>
        private void HandleResumed()
        {
            _optionPanel?.Close();
            _giveUp.Close();
            _pauseWindowView.Hide();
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
            if (!_transitionExecutor.IsTransitioning && _battlePauseController.IsPaused)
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
            _ = _transitionExecutor.ExecuteAsync(() => _stageResultController.RetryAsync(), "ステージのリスタート");
        }

        /// <summary>
        ///     ステージをあきらめて、注入された戻り先へ遷移します。
        /// </summary>
        private void ExecuteGiveUp()
        {
            _ = _transitionExecutor.ExecuteAsync(
                () => _giveUpTransition.GiveUpAsync(gameObject.scene.name),
                "ステージをあきらめる遷移");
        }

        /// <summary>
        ///     設定パネルを、設定画面と同じ音量・環境設定のViewModelとCommandへ結びつけます。
        /// </summary>
        private void BuildOptionPanel()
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
                return;
            }

            _optionPanel = new PauseOptionPanelAssembler(
                _optionPanelView,
                _pauseWindowView,
                _battlePauseController,
                _transitionExecutor);
            _optionPanel.Build(_content.ViewModel, audioSettingsContainer, environmentSettingsContainer);
        }

        /// <summary>
        ///     あきらめるボタンと確認ダイアログを結びつけます。
        /// </summary>
        private void BuildGiveUp()
        {
            if (_giveUpConfirmDialogView == null)
            {
                Debug.LogWarning($"[{nameof(PauseWindowInitializer)}] {nameof(PauseGiveUpConfirmDialogView)} が設定されていないため、確認せずにあきらめます。", this);
            }

            _giveUp = new PauseGiveUpAssembler(
                _giveUpConfirmDialogView,
                _pauseWindowView,
                _battlePauseController,
                _transitionExecutor,
                ExecuteGiveUp);
            _giveUp.Build(_content.ViewModel);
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
            _battlePauseController.OnResumeCountdownStarted -= HandleResumed;
            _battlePauseController.OnScenarioPauseEnded -= HandleScenarioPauseEnded;
            _pauseWindowView.OnRestartRequested -= HandleRestartRequested;
            _pauseWindowView.OnCancelRequested -= HandleCancelRequested;
            _pauseWindowView.UnbindCancelInput();
            _optionPanel?.Dispose();
            _optionPanel = null;
            _giveUp?.Dispose();
            _giveUp = null;
            _countdownSubscription?.Dispose();
            _countdownSubscription = null;
            _content?.Dispose();
            _content = null;
            _inputMapController = null;
            _isSubscribed = false;
        }
    }
}
