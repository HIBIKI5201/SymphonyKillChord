using KillChord.Runtime.Adaptor;
using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.OutGame.Scenario;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Enemy;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Sequence;
using KillChord.Runtime.Composition.InGame.Skill;
using KillChord.Runtime.Composition.Persistent.Input;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using KillChord.Runtime.Domain.OutGame.Scenario;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.InfraStructure.OutGame.Scenario;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.Persistent.Localization;
using KillChord.Runtime.View;
using KillChord.Runtime.View.InGame.Combo;
using KillChord.Runtime.View.InGame.Mission;
using KillChord.Runtime.View.OutGame.Scenario;
using KillChord.Runtime.View.Persistent.Input;
using KillChord.Runtime.View.Persistent.Voice;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using KillChord.Runtime.Adaptor.InGame.Combo;
using AnimationEventData = KillChord.Runtime.Domain.OutGame.Scenario.AnimationEvent;

namespace KillChord.Runtime.Composition.InGame.Mission
{
    /// <summary>
    ///     インゲームにおけるミッションシステムの初期化を行うクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Mission/InGameMissionInitializer")]
    public class InGameMissionInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(InGameMissionInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 600;

        /// <summary>
        ///     OutGameで選択されたミッションIDから、ミッション定義を非同期で解決します。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            // アウトゲームで選択されたミッションが必要。
            SelectedMissionState selectedMissionState = ServiceLookup.GetOrNull<SelectedMissionState>();
            if (selectedMissionState == null
                || !selectedMissionState.HasSelectedMission)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] OutGameでミッションが選択されていません。",
                    this);
                return false;
            }

            // ミッション定義と敵のミッションキーのリポジトリを読み込む。
            _loadedMissionDefinitionRepository =
                await _missionDefinitionRepositoryKey.LoadAssetAsync<MissionDefinitionRepository>(this, cancellationToken);
            _loadedEnemyMissionKeyRepository =
                await _enemyMissionKeyRepositoryKey.LoadAssetAsync<EnemyMissionKeyRepository>(this, cancellationToken);

            if (_loadedMissionDefinitionRepository == null || _loadedEnemyMissionKeyRepository == null)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] ミッション関連リポジトリのロードに失敗しました。",
                    this);
                return false;
            }

            // 選択されたミッションの定義を作る。開発用の画面から別のミッションを指定された場合は、そちらを作る。
            if (!_loadedMissionDefinitionRepository.TryCreateMissionDefinition(
                    ResolvePlayMissionId(selectedMissionState.CurrentMissionId),
                    _loadedEnemyMissionKeyRepository,
                    out _resolvedMissionDefinition))
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] ミッションIDに対応する定義が見つかりません。",
                    this);
                return false;
            }

            // シナリオを再生するミッションの場合だけ、シナリオ用のアセットを読み込む。
            if (!RequiresScenarioPlayback())
            {
                return true;
            }

            try
            {
                _loadedBackgroundCatalog =
                    await _backgroundCatalogKey.LoadAssetAsync<BackgroundCatalogAsset>(this, cancellationToken);
                _loadedAnimationCatalog =
                    await _animationCatalogKey.LoadAssetAsync<AnimationCatalogAsset>(this, cancellationToken);
                _loadedPortraitCatalog =
                    await _portraitCatalogKey.LoadAssetAsync<PortraitCatalogAsset>(this, cancellationToken);
                _loadedScenarioSettings =
                    await _scenarioSettingsKey.LoadAssetAsync<ScenarioSettingsAsset>(this, cancellationToken);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return false;
            }

            if (_loadedBackgroundCatalog == null
                || _loadedAnimationCatalog == null
                || _loadedPortraitCatalog == null
                || _loadedScenarioSettings == null)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] シナリオ再生に必要なアセットのロードに失敗しました。", this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     ミッションシステムを構築してContainerを登録します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            if (!TryBuildScenarioPlayback())
            {
                return false;
            }

            if (!TryInitialize(out MissionRuntimeService missionRuntimeService))
            {
                return false;
            }

            MissionEventController missionEventController = ServiceLookup.GetOrNull<MissionEventController>();
            if (missionEventController == null)
            {
                Debug.LogError($"[{nameof(InGameMissionInitializer)}] {nameof(MissionEventController)} を取得できませんでした。", this);
                return false;
            }

            // 時計型のリズムUIを使うミッションの場合だけ、その状態と、時計に合わせた攻撃の判定を差し込む。
            // 状態はステップ進入時アクションで切り替え、リズムガイドの初期化で表示に結合する。
            BuildAttackActionClassifier(missionRuntimeService.MissionDefinition);

            // 目標ステップで個別に隠すUIの状態は、どのミッションでも用意する。UIの初期化で表示に結合する。
            _hudVisibilityState = new MissionHudVisibilityState();
            _moduleContainer = new MissionModuleContainer(
                missionRuntimeService, missionEventController, _hudVisibilityState, _rhythmClockState);
            Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
            _isModuleRegistered = true;
            return true;
        }

        /// <summary>
        ///     プレイヤー戦闘イベントとミッション実績記録を結合します。
        /// </summary>
        /// <returns> 結合に成功した場合はtrueです。 </returns>
        public override bool Ready()
        {
            // 前回のチュートリアル用の表示を破棄し、依存するモジュールを取得する。
            DisposeTutorialFeedback();

            PlayerModuleContainer playerModuleContainer =
                ServiceLookup.GetOrNull<PlayerModuleContainer>();
            SkillModuleContainer skillModuleContainer =
                ServiceLookup.GetOrNull<SkillModuleContainer>();
            MusicSyncModuleContainer musicSyncModuleContainer =
                ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            TargetSystemController targetSystemController = ServiceLookup.GetOrNull<TargetSystemController>();
            if (playerModuleContainer == null
                || playerModuleContainer.PlayerEntity == null
                || playerModuleContainer.PlayerController == null
                || playerModuleContainer.PlayerAttackController == null
                || skillModuleContainer?.SkillController == null
                || musicSyncModuleContainer?.MusicSyncService == null
                || targetSystemController == null)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] プレイヤー戦闘モジュールまたは音楽同期サービスを取得できませんでした。",
                    this);
                return false;
            }

            // メトロノーム型のリズムUIを使うミッションでは、攻撃そのものを振り子の位置で判定する。
            // 使わないミッションではnullを渡し、前のミッションの判定を残さない。
            playerModuleContainer.PlayerAttackController.SetRhythmJudge(CreateRhythmClockAttackJudge());

            // プレイヤーの行動をミッションの進行へ記録するコントローラーを作る。
            MissionProgressRecorderController recorderController =
                new MissionProgressRecorderController(
                    _moduleContainer.MissionRuntimeService.MissionProgress,
                    _moduleContainer.MissionEventController,
                    _comboHudPresenter,
                    _attackActionClassifier);
            recorderController.Bind(
                playerModuleContainer.PlayerEntity,
                playerModuleContainer.PlayerController,
                playerModuleContainer.PlayerAttackController,
                skillModuleContainer.SkillController,
                targetSystemController,
                musicSyncModuleContainer.MusicSyncService);
            _recorderController = recorderController;

            // ステップのポップアップと、ミッション中のプレイヤーのバフを制御するコントローラーを作る。
            if (_missionStepPopupView != null)
            {
                _popupController = new MissionStepPopupController(
                    _moduleContainer.MissionRuntimeService,
                    _moduleContainer.MissionEventController,
                    _moduleContainer.MissionRuntimeService.MissionDefinition.ClearCondition,
                    CreatePopupView(),
                    playerModuleContainer.InputSuppressionState,
                    _popupInputSuppressionDuration);
                BindPopupConfirmInputs();
            }
            _playerBuffController = new MissionPlayerBuffController(
                _moduleContainer.MissionRuntimeService,
                _moduleContainer.MissionRuntimeService.MissionDefinition.ClearCondition,
                playerModuleContainer.PlayerEntity);

            // ステップ開始時のアクションを実行する処理を用意する。会話がある場合は会話の処理も加える。
            EnemyModuleContainer enemyModuleContainer = ServiceLookup.GetOrNull<EnemyModuleContainer>();
            List<IMissionStepEntryActionExecutor> entryActionExecutors = new()
            {
                new SetSkillExecutionEnabledStepEntryActionExecutor(playerModuleContainer.PlayerActionRestrictionState),
                new ToggleEnemyBattleAiStepEntryActionExecutor(enemyModuleContainer.EnemyBattleAIRegistry),
                new SetEnemyInvincibleStepEntryActionExecutor(enemyModuleContainer.EnemyInvincibilityRegistry),
                new PlayVoiceStepEntryActionExecutor(_missionVoiceSource),
                new SetHudVisibilityStepEntryActionExecutor(_hudVisibilityState)
            };
            if (_rhythmClockState != null)
            {
                entryActionExecutors.Add(new SetRhythmClockStepEntryActionExecutor(_rhythmClockState));
            }
            if (!TryInitializeDialogue(entryActionExecutors))
            {
                return false;
            }

            _stepEntryActionController = new MissionStepEntryActionController(
                _moduleContainer.MissionRuntimeService,
                _moduleContainer.MissionRuntimeService.MissionDefinition.ClearCondition,
                entryActionExecutors);

            // シナリオを再生するミッションの場合は、シナリオの制御を初期化する。
            if (_scenarioUsecase != null
                && !TryInitializeMissionScenarioController())
            {
                return false;
            }

            InitializeTutorialFeedback(playerModuleContainer);
            return true;
        }

        /// <summary>
        ///     初期化処理を行います。
        /// </summary>
        /// <param name="missionRuntimeService"> 構築したミッション実行サービスです。 </param>
        /// <returns> 初期化に成功した場合はtrue。 </returns>
        public bool TryInitialize(out MissionRuntimeService missionRuntimeService)
        {
            missionRuntimeService = null;

            // 参照と、解決済みのミッション定義を確認する。
            if (!ValidateReferences())
            {
                return false;
            }

            if (_resolvedMissionDefinition == null)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] " +
                    "ミッション定義が解決されていません。",
                    this);

                return false;
            }

            // ミッションの進行を管理するサービスを作る。
            MissionDefinition definition = _resolvedMissionDefinition;
            MissionProgress progress = new MissionFactory().CreateMissionProgress();

            missionRuntimeService = new MissionRuntimeService(
                definition,
                progress,
                new MissionTimeAdvanceUseCase(),
                new MissionEnemyKilledUseCase(),
                new MissionActionPerformedUseCase(),
                new MissionPlayerDeadUseCase(),
                new MissionRuleRunner(definition),
                new MissionEvaluationRunner());

            // HUD・イベント・コンボ表示を作り、ビューを初期化する。
            MissionHudViewModel missionHudViewModel = new MissionHudViewModel();

            MissionHudPresenter missionHudPresenter = new MissionHudPresenter(
                missionRuntimeService,
                missionHudViewModel,
                new UiCommonTextProvider());

            MissionEventController missionEventController = new MissionEventController(
                missionRuntimeService,
                missionHudPresenter);

            ComboHudViewModel comboHudViewModel = new ComboHudViewModel();
            _comboHudPresenter = new ComboHudPresenter(comboHudViewModel);

            _missionHudView.Initialize(missionHudViewModel);
            _missionLoopView.Initialize(missionEventController);
            _comboHudView.Initialize(comboHudViewModel, _comboVisibleCount);

            missionHudPresenter.Present();

            // 他のモジュールから使えるよう登録する。
            Partitura.Register(missionRuntimeService, LifetimeEnum.Persistent);
            Partitura.Register(missionEventController, LifetimeEnum.Persistent);

            _registeredMissionRuntimeService = true;
            _registeredMissionEventController = true;

            return true;
        }

        /// <summary>
        ///     登録済みContainerを解除します。
        /// </summary>
        public override void Shutdown()
        {
            // コントローラーとビューを破棄する。
            DisposeTutorialFeedback();
            _recorderController?.Dispose();
            UnbindPopupConfirmInputs();
            _popupController?.Dispose();
            _mobileTapPopupConfirmInput?.Dispose();
            _mobileTapPopupConfirmInput = null;
            _playerBuffController?.Dispose();
            _stepEntryActionController?.Dispose();
            _dialogueController?.Dispose();
            if (_dialogueViewModel != null)
            {
                _missionDialogueView?.Shutdown();
                _dialogueViewModel.Dispose();
                _dialogueViewModel = null;
                _dialogueController = null;
            }
            if (_scenarioController != null)
            {
                _scenarioController.OnScenarioPlaybackStarted -= HandleScenarioPlaybackStarted;
                _scenarioController.OnScenarioPlaybackEnded -= HandleScenarioPlaybackEnded;
                _scenarioController.Dispose();
                _scenarioController = null;
            }

            if (_scenarioView != null) { _scenarioView.EndPlayback(); }
            SetScenarioDisplayActive(false);

            // 読み込んだアセットを解放し、参照を消す。
            _missionDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            _enemyMissionKeyRepositoryKey.ReleaseLoadedAsset(this);
            _backgroundCatalogKey.ReleaseLoadedAsset(this);
            _animationCatalogKey.ReleaseLoadedAsset(this);
            _portraitCatalogKey.ReleaseLoadedAsset(this);
            _scenarioSettingsKey.ReleaseLoadedAsset(this);
            _loadedMissionDefinitionRepository = null;
            _loadedEnemyMissionKeyRepository = null;
            _resolvedMissionDefinition = null;
            _loadedBackgroundCatalog = null;
            _loadedAnimationCatalog = null;
            _loadedPortraitCatalog = null;
            _loadedScenarioSettings = null;
            _scenarioUsecase = null;
            _scenarioInputController = null;
            _scenarioViewModel = null;

            // 登録したコンテナを解除する。
            if (!_isModuleRegistered)
            {
                return;
            }

            Partitura.Unregister<MissionModuleContainer>();
            _moduleContainer = null;
            _rhythmClockState = null;
            _attackActionClassifier = null;
            _isModuleRegistered = false;
        }

        /// <summary>
        ///     色指定攻撃とスキル課題の表示を成立通知へ結合します。表示参照不足は進行を妨げません。
        /// </summary>
        /// <param name="playerModuleContainer"> 攻撃Signalを保持するプレイヤーContainerです。 </param>
        private void InitializeTutorialFeedback(PlayerModuleContainer playerModuleContainer)
        {
            if (_tutorialAttackFeedbackView == null
                || playerModuleContainer.PlayerAttackSignal == null
                || !Partitura.TryGet(out SelectedBattleStageState selectedBattleStageState))
            {
                Debug.LogWarning($"[{nameof(InGameMissionInitializer)}] 色指定攻撃の表示参照を取得できないため、フィードバック表示を省略します。", this);
                return;
            }

            _tutorialAttackFeedbackPresenter = new TutorialAttackFeedbackPresenter(
                playerModuleContainer.PlayerAttackSignal,
                () => Partitura.TryGet(out MissionRuntimeService mission) ? mission : null,
                selectedBattleStageState,
                _tutorialAttackFeedbackView,
                _attackActionClassifier);
            _tutorialSkillFeedbackPresenter = new TutorialSkillFeedbackPresenter(
                () => Partitura.TryGet(out MissionRuntimeService mission) ? mission : null,
                selectedBattleStageState,
                _tutorialAttackFeedbackView);
        }

        /// <summary>
        ///     再初期化・終了・破棄時に攻撃・スキル購読と表示中のフィードバックを解放します。
        /// </summary>
        private void DisposeTutorialFeedback()
        {
            _tutorialSkillFeedbackPresenter?.Dispose();
            _tutorialSkillFeedbackPresenter = null;
            _tutorialAttackFeedbackPresenter?.Dispose();
            _tutorialAttackFeedbackPresenter = null;
            if (_tutorialAttackFeedbackView != null)
            {
                _tutorialAttackFeedbackView.ClearFeedback();
            }
        }

        /// <summary>
        ///     説明ポップアップのViewを生成します。
        ///     スマートフォンでは、表示中に画面のタップを受け付けるデコレータで包みます。
        /// </summary>
        /// <returns> ポップアップ表示に使用するViewです。 </returns>
        private IMissionStepPopupView CreatePopupView()
        {
#if UNITY_ANDROID || UNITY_IOS
            // スマホ用UIが無効な環境では、従来どおりポップアップのみを表示する。
            MobileInput mobileInput = FindAnyObjectByType<MobileInput>();
            if (mobileInput != null
                && mobileInput.gameObject.activeInHierarchy)
            {
                _mobileTapPopupConfirmInput = MobileTapPopupConfirmInput.Create();
                return new MobileTapPopupViewDecorator(_missionStepPopupView, _mobileTapPopupConfirmInput);
            }
#endif
            return _missionStepPopupView;
        }

        /// <summary>
        ///     説明ポップアップを閉じる入力(PCのUI決定ボタン、スマホの画面タップ)をControllerへ結びます。
        /// </summary>
        private void BindPopupConfirmInputs()
        {
            if (Partitura.TryGet(out PlayerInputView playerInputView)
                && playerInputView.TryGetComponent(out PlayerInput playerInput))
            {
                _popupSubmitInput = new PopupSubmitInput(playerInput);
                _popupSubmitInput.OnSubmitted += _popupController.HandleSubmitInput;
            }
            else
            {
                Debug.LogWarning(
                    $"[{nameof(InGameMissionInitializer)}] PlayerInputを取得できないため、決定ボタンで説明ポップアップを閉じられません。",
                    this);
            }

            if (_mobileTapPopupConfirmInput != null)
            {
                _mobileTapPopupConfirmInput.OnTapped += _popupController.HandleScreenTap;
            }
        }

        /// <summary>
        ///     説明ポップアップを閉じる入力の購読を解除します。
        /// </summary>
        private void UnbindPopupConfirmInputs()
        {
            if (_popupSubmitInput != null)
            {
                _popupSubmitInput.OnSubmitted -= _popupController.HandleSubmitInput;
                _popupSubmitInput.Dispose();
                _popupSubmitInput = null;
            }

            if (_mobileTapPopupConfirmInput != null && _popupController != null)
            {
                _mobileTapPopupConfirmInput.OnTapped -= _popupController.HandleScreenTap;
            }
        }

        [SerializeField, Tooltip("ミッション情報を表示するHUDのビュー。")] private MissionHudView _missionHudView;
        [SerializeField, Tooltip("ミッションの更新処理を行うループのビュー。")] private MissionLoopView _missionLoopView;
        [SerializeField, Tooltip("目標ステップの説明ポップアップを表示するビュー。未設定の場合はポップアップ機能を使用しない。")] private MissionStepPopupView _missionStepPopupView;
        [SerializeField, Tooltip("現在のコンボ数を表示するビュー。")] private ComboHudView _comboHudView;
        [SerializeField, Tooltip("チュートリアルの色指定攻撃の成功・失敗を表示します。未設定でもミッション進行は継続します。")]
        private TutorialAttackFeedbackView _tutorialAttackFeedbackView;
        [SerializeField, Min(0f), Tooltip("説明ポップアップ表示直後にプレイヤー入力を無効化する秒数。")] private float _popupInputSuppressionDuration = MissionStepPopupController.DefaultInputSuppressionDuration;
        [SerializeField, SourceDataAddress, Tooltip("ミッション定義リポジトリの Addressables キーです。")]
        private string _missionDefinitionRepositoryKey;
        [SerializeField, SourceDataAddress, Tooltip("敵ミッションキーリポジトリの Addressables キーです。")]
        private string _enemyMissionKeyRepositoryKey;
        [SerializeField, Tooltip("ミッションのステップ開始時にボイス再生用VoiceSourceです。")]
        private VoiceSource _missionVoiceSource;
        [SerializeField, Tooltip("Ingame会話のViewです。")]
        private MissionDialogueView _missionDialogueView;
        [SerializeField, Tooltip("シナリオ表示と入力をまとめて有効化するルート。ScenarioViewとScenarioInputViewを子に配置します。")]
        private GameObject _scenarioRoot;
        [SerializeField, Tooltip("インゲームで使用するシナリオ表示View。ScenarioPlaybackClearConditionを使う場合に必須です。")]
        private ScenarioView _scenarioView;
        [SerializeField, Tooltip("インゲームで使用するシナリオ入力View。ScenarioPlaybackClearConditionを使う場合に必須です。")]
        private ScenarioInputView _scenarioInputView;
        [SerializeField, SourceDataAddress, Tooltip("背景カタログの Addressables キーです。")]
        private string _backgroundCatalogKey = "BackgroundCatalogAsset";
        [SerializeField, SourceDataAddress, Tooltip("アニメーションカタログの Addressables キーです。")]
        private string _animationCatalogKey = "AnimationCatalogAsset";
        [SerializeField, SourceDataAddress, Tooltip("立ち絵カタログの Addressables キーです。")]
        private string _portraitCatalogKey = "PortraitCatalogAsset";
        [SerializeField, SourceDataAddress, Tooltip("シナリオ設定の Addressables キーです。")]
        private string _scenarioSettingsKey = "ScenarioSettingsAsset";
        [SerializeField, Min(0), Tooltip("コンボ数が表示される最小値。")]
        private int _comboVisibleCount = 3;

        private bool _registeredMissionRuntimeService;
        private bool _registeredMissionEventController;
        private bool _isModuleRegistered;
        private MissionModuleContainer _moduleContainer;
        private RhythmClockState _rhythmClockState;
        private MissionHudVisibilityState _hudVisibilityState;
        private IAttackActionClassifier _attackActionClassifier;
        private MissionProgressRecorderController _recorderController;
        private TutorialAttackFeedbackPresenter _tutorialAttackFeedbackPresenter;
        private TutorialSkillFeedbackPresenter _tutorialSkillFeedbackPresenter;
        private MissionStepPopupController _popupController;
        private MobileTapPopupConfirmInput _mobileTapPopupConfirmInput;
        private PopupSubmitInput _popupSubmitInput;
        private MissionPlayerBuffController _playerBuffController;
        private MissionStepEntryActionController _stepEntryActionController;
        private MissionDialogueController _dialogueController;
        private MissionDialogueViewModel _dialogueViewModel;
        private MissionScenarioController _scenarioController;
        private ComboHudPresenter _comboHudPresenter;
        private MissionDefinitionRepository _loadedMissionDefinitionRepository;
        private EnemyMissionKeyRepository _loadedEnemyMissionKeyRepository;
        private MissionDefinition _resolvedMissionDefinition;
        private BackgroundCatalogAsset _loadedBackgroundCatalog;
        private AnimationCatalogAsset _loadedAnimationCatalog;
        private PortraitCatalogAsset _loadedPortraitCatalog;
        private ScenarioSettingsAsset _loadedScenarioSettings;
        private ScenarioUseCase _scenarioUsecase;
        private ScenarioInputController _scenarioInputController;
        private ScenarioViewModel _scenarioViewModel;

        /// <summary>
        ///     Mission定義にシナリオ再生ステップがあるか確認します。
        /// </summary>
        /// <returns>シナリオ再生ステップがある場合はtrue</returns>
        private bool RequiresScenarioPlayback()
        {
            return _resolvedMissionDefinition != null
                && _resolvedMissionDefinition.ClearCondition.HasStepWithCondition<ScenarioPlaybackClearCondition>();
        }

        /// <summary>
        ///     会話を使用するMissionに限り、既存のポーズとゲーム開始ライフサイクルへ結合します。
        /// </summary>
        private bool TryInitializeDialogue(List<IMissionStepEntryActionExecutor> executors)
        {
            // いずれかのステップに会話があるかを調べる。無ければ会話の処理は用意しない。
            ObjectiveSequenceClearCondition sequence = _resolvedMissionDefinition.ClearCondition;
            bool hasDialogue = false;
            for (int i = 0; i < sequence.StepCount; i++)
            {
                foreach (IMissionStepEntryAction action in sequence.GetStep(i).EntryActions)
                {
                    hasDialogue |= action is PlayDialogueStepEntryAction;
                }
            }
            if (!hasDialogue)
            {
                return true;
            }
            // 会話に必要なビュー・ボイス・ポーズの参照を確認する。
            InGamePlayDirector playDirector = FindAnyObjectByType<InGamePlayDirector>();
            SequenceModuleContainer sequenceContainer = ServiceLookup.GetOrNull<SequenceModuleContainer>();
            if (_missionDialogueView == null || _missionVoiceSource == null || playDirector == null
                || sequenceContainer?.BattlePauseController == null)
            {
                Debug.LogError($"[{nameof(InGameMissionInitializer)}] 会話View、VoiceSource、ゲーム開始またはポーズの参照が不足しています。", this);
                return false;
            }
            // 会話の ViewModel とコントローラーを作り、ステップ開始時のアクションとして登録する。
            _dialogueViewModel = new MissionDialogueViewModel();
            _dialogueController = new MissionDialogueController(_moduleContainer.MissionRuntimeService,
                sequenceContainer.BattlePauseController, _missionVoiceSource, new MissionDialoguePresenter(_dialogueViewModel));
            _missionDialogueView.Initialize(_dialogueViewModel, _dialogueController);
            playDirector.AddGamePlayControllable(_missionDialogueView);
            executors.Add(_dialogueController);
            return true;
        }

        /// <summary>
        ///     Scenarioモジュールの既存実装を使い、インゲーム用の再生スタックを構築します。
        /// </summary>
        /// <returns>構築に成功した場合はtrue</returns>
        private bool TryBuildScenarioPlayback()
        {
            // シナリオを再生しないミッションでは何もしない。
            if (!RequiresScenarioPlayback())
            {
                return true;
            }

            if (!ValidateScenarioPlaybackReferences())
            {
                return false;
            }

            // シナリオの読み込み・表示・進行に必要なリポジトリとプレゼンターを作る。
            ScenarioAdvanceGate advanceGate = new();
            _scenarioViewModel = new ScenarioViewModel();
            ScenarioHandlerRepository handlerRepo = new();
            IScenarioRepository scenarioRepository = new ScenarioRepository();
            IBackgroundRepository backgroundRepository = new BackgroundRepository(_loadedBackgroundCatalog);
            IAnimationRepository animationRepository = new AnimationRepository(_loadedAnimationCatalog);
            IPortraitRepository portraitRepository = new PortraitRepository(_loadedPortraitCatalog);
            IScenarioSettingsRepository scenarioSettingsRepository = new ScenarioSettingsRepository(_loadedScenarioSettings);

            TextPresenter textPresenter = new(_scenarioViewModel);
            FadePresenter fadePresenter = new(_scenarioViewModel);
            BackgroundPresenter backgroundPresenter = new(_scenarioViewModel);
            AnimationPresenter animationPresenter = new(_scenarioViewModel);
            PortraitPresenter portraitPresenter = new(_scenarioViewModel);
            LayerPresenter layerPresenter = new(_scenarioViewModel);
            ScenarioPresenterFacade presenterFacade = new(
                textPresenter,
                fadePresenter,
                backgroundPresenter,
                animationPresenter,
                portraitPresenter,
                layerPresenter,
                _scenarioViewModel,
                _scenarioViewModel);

            // シナリオの進行を管理するユースケースと、入力の制御を作る。
            _scenarioUsecase = new ScenarioUseCase(
                scenarioRepository,
                handlerRepo,
                advanceGate,
                presenterFacade,
                presenterFacade,
                scenarioSettingsRepository);
            TextEventHandler textEventHandler = new(
                presenterFacade,
                _scenarioUsecase,
                _scenarioUsecase,
                scenarioSettingsRepository);
            _scenarioInputController = new ScenarioInputController(
                advanceGate,
                textEventHandler,
                _scenarioUsecase,
                _scenarioUsecase);
            // イベントの種類ごとのハンドラーを登録する。
            FadeEventHandler fadeEventHandler = new(presenterFacade);
            BackgroundEventHandler backgroundEventHandler = new(presenterFacade, backgroundRepository);
            AnimationEventHandler animationEventHandler = new(presenterFacade, animationRepository);
            PortraitEventHandler portraitEventHandler = new(presenterFacade, portraitRepository);
            LayerEventHandler layerEventHandler = new(presenterFacade);
            handlerRepo.Register<TextEvent>(textEventHandler.HandleAsync);
            handlerRepo.Register<FadeEvent>(fadeEventHandler.HandleAsync);
            handlerRepo.Register<BackgroundEvent>(backgroundEventHandler.HandleAsync);
            handlerRepo.Register<AnimationEventData>(animationEventHandler.HandleAsync);
            handlerRepo.Register<PortraitEvent>(portraitEventHandler.HandleAsync);
            handlerRepo.Register<LayerEvent>(layerEventHandler.HandleAsync);

            // 表示レイヤーの並び順を設定し、ビューを初期化する。
            List<string> layerOrder = new(_loadedScenarioSettings.LayerBackToFront.Count);
            for (int i = 0; i < _loadedScenarioSettings.LayerBackToFront.Count; i++)
            {
                layerOrder.Add(_loadedScenarioSettings.LayerBackToFront[i].ToString());
            }

            _scenarioView.Initialize(
                _scenarioViewModel,
                BuildBackgroundMap(_loadedBackgroundCatalog),
                BuildAnimationMap(_loadedAnimationCatalog),
                BuildPortraitMap(_loadedPortraitCatalog),
                layerOrder);
            SetScenarioDisplayActive(false);
            return true;
        }

        /// <summary>
        ///     Missionとシナリオ再生を結合します。
        /// </summary>
        /// <returns>結合に成功した場合はtrueです。</returns>
        private bool TryInitializeMissionScenarioController()
        {
            // 入力とバトルのポーズの制御を取得する。
            InputComposition inputComposition = ServiceLookup.GetOrNull<InputComposition>();
            SequenceModuleContainer sequenceModuleContainer = ServiceLookup.GetOrNull<SequenceModuleContainer>();
            if (inputComposition == null
                || inputComposition.GetInputView == null
                || inputComposition.GetInputMapController == null
                || sequenceModuleContainer?.BattlePauseController == null)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] シナリオ再生に必要な入力または戦闘ポーズのモジュールを取得できませんでした。", this);
                return false;
            }

            // シナリオの入力とミッションのシナリオ制御を初期化し、再生の開始・終了を購読する。
            _scenarioInputView.Initialize(
                _scenarioInputController,
                inputComposition.GetInputView,
                _scenarioViewModel);
            _scenarioController = new MissionScenarioController(
                _moduleContainer.MissionRuntimeService,
                _moduleContainer.MissionRuntimeService.MissionDefinition.ClearCondition,
                _scenarioUsecase,
                sequenceModuleContainer.BattlePauseController,
                new InGameScenarioInputModeController(inputComposition.GetInputMapController));
            _scenarioController.OnScenarioPlaybackStarted += HandleScenarioPlaybackStarted;
            _scenarioController.OnScenarioPlaybackEnded += HandleScenarioPlaybackEnded;
            _scenarioController.Start();
            return true;
        }

        /// <summary>
        ///     シナリオ再生開始時に表示を有効化します。
        /// </summary>
        private void HandleScenarioPlaybackStarted()
        {
            SetScenarioDisplayActive(true);
            _scenarioInputView.RestoreUIForPlayback();
            _scenarioView.PrepareForPlayback();
        }

        /// <summary>
        ///     シナリオ再生終了時に表示を無効化します。
        /// </summary>
        private void HandleScenarioPlaybackEnded()
        {
            _scenarioView.EndPlayback();
            SetScenarioDisplayActive(false);
        }

        /// <summary>
        ///     シナリオ表示用のルートを有効または無効にします。
        /// </summary>
        /// <param name="isActive">有効にする場合はtrueです。</param>
        private void SetScenarioDisplayActive(bool isActive)
        {
            if (isActive)
            {
                if (_scenarioRoot != null && !_scenarioRoot.activeSelf)
                {
                    _scenarioRoot.SetActive(true);
                }

                if (_scenarioView != null && !_scenarioView.gameObject.activeSelf)
                {
                    _scenarioView.gameObject.SetActive(true);
                }
                return;
            }

            if (_scenarioView != null && _scenarioView.gameObject.activeSelf)
            {
                _scenarioView.gameObject.SetActive(false);
            }

            if (_scenarioRoot != null && _scenarioRoot.activeSelf)
            {
                _scenarioRoot.SetActive(false);
            }
        }

        /// <summary>
        ///     シナリオ再生で使用するInspector参照を検証します。
        /// </summary>
        /// <returns>参照が有効な場合はtrueです。</returns>
        private bool ValidateScenarioPlaybackReferences()
        {
            if (_scenarioRoot == gameObject
                || _scenarioRoot == null
                || _scenarioView == null
                || _scenarioInputView == null
                || string.IsNullOrWhiteSpace(_backgroundCatalogKey)
                || string.IsNullOrWhiteSpace(_animationCatalogKey)
                || string.IsNullOrWhiteSpace(_portraitCatalogKey)
                || string.IsNullOrWhiteSpace(_scenarioSettingsKey))
            {
                Debug.LogError($"[{nameof(InGameMissionInitializer)}] シナリオ表示関連の参照か、Addressablesキーの設定が不足です。", this);
                return false;
            }
            return true;
        }

        /// <summary>
        ///     背景アセット参照用の辞書を構築します。
        /// </summary>
        /// <param name="catalog">背景カタログです。</param>
        /// <returns>アセットキーをキーにした背景一覧です。</returns>
        private static IReadOnlyDictionary<string, Sprite> BuildBackgroundMap(BackgroundCatalogAsset catalog)
        {
            Dictionary<string, Sprite> map = new(StringComparer.Ordinal);
            if (catalog == null)
            {
                return map;
            }

            for (int i = 0; i < catalog.Entries.Count; i++)
            {
                BackgroundCatalogEntry entry = catalog.Entries[i];
                if (entry.Id.Id == 0 || entry.Asset == null)
                {
                    continue;
                }

                string key = string.IsNullOrWhiteSpace(entry.AssetKey) ? entry.Asset.name : entry.AssetKey;
                map[key] = entry.Asset;
            }

            return map;
        }

        /// <summary>
        ///     アニメーションアセット参照用の辞書を構築します。
        /// </summary>
        /// <param name="catalog">アニメーションカタログです。</param>
        /// <returns>アセットキーをキーにしたアニメーション一覧です。</returns>
        private static IReadOnlyDictionary<string, AnimationClip> BuildAnimationMap(AnimationCatalogAsset catalog)
        {
            Dictionary<string, AnimationClip> map = new(StringComparer.Ordinal);
            if (catalog == null)
            {
                return map;
            }

            for (int i = 0; i < catalog.Entries.Count; i++)
            {
                AnimationCatalogEntry entry = catalog.Entries[i];
                if (entry.Id.Id == 0 || entry.Asset == null)
                {
                    continue;
                }

                string key = string.IsNullOrWhiteSpace(entry.AssetKey) ? entry.Asset.name : entry.AssetKey;
                map[key] = entry.Asset;
            }

            return map;
        }

        /// <summary>
        ///     立ち絵アセット参照用の辞書を構築します。
        /// </summary>
        /// <param name="catalog">立ち絵カタログです。</param>
        /// <returns>アセットキーをキーにした立ち絵一覧です。</returns>
        private static IReadOnlyDictionary<string, Sprite> BuildPortraitMap(PortraitCatalogAsset catalog)
        {
            Dictionary<string, Sprite> map = new(StringComparer.Ordinal);
            if (catalog == null)
            {
                return map;
            }

            for (int i = 0; i < catalog.Entries.Count; i++)
            {
                PortraitCatalogEntry entry = catalog.Entries[i];
                if (entry.Id.Id == 0 || entry.Asset == null)
                {
                    continue;
                }

                string key = string.IsNullOrWhiteSpace(entry.AssetKey) ? entry.Asset.name : entry.AssetKey;
                map[key] = entry.Asset;
            }

            return map;
        }

        /// <summary>
        ///     チュートリアルのフィードバックを破棄し、登録したサービスを解除する。
        /// </summary>
        private void OnDestroy()
        {
            DisposeTutorialFeedback();
            if (_registeredMissionRuntimeService)
            {
                Partitura.Unregister<MissionRuntimeService>();
                _registeredMissionRuntimeService = false;
            }

            if (_registeredMissionEventController)
            {
                Partitura.Unregister<MissionEventController>();
                _registeredMissionEventController = false;
            }
        }

        /// <summary>
        ///     Inspector参照を検証します。
        /// </summary>
        /// <returns> 参照が有効な場合はtrue。 </returns>
        private bool ValidateReferences()
        {
            if (_missionHudView == null)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] " +
                    $"{nameof(_missionHudView)}が設定されていません。",
                    this);

                return false;
            }

            if (_missionLoopView == null)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] " +
                    $"{nameof(_missionLoopView)}が設定されていません。",
                    this);

                return false;
            }
            if (_comboHudView == null)
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] " +
                    $"{nameof(_comboHudView)}が設定されていません。",
                    this);

                return false;
            }

            return true;
        }

        /// <summary>
        ///     実際に遊ぶミッションのIDを決めます。
        ///     <para>
        ///         開発用の画面から別のミッションが指定され、その定義がある場合は、そのミッションにします。
        ///         指定されたミッションが一覧にない場合は警告を出し、選ばれたIDのままにします。
        ///         クリアの記録などは、選ばれたミッションのIDのまま扱います。
        ///     </para>
        /// </summary>
        /// <param name="selectedMissionId"> アウトゲームで選ばれたミッションのIDです。 </param>
        /// <returns> 定義を作るミッションのIDです。 </returns>
        private MissionId ResolvePlayMissionId(MissionId selectedMissionId)
        {
            IMissionDefinitionOverride missionOverride = PlayConfiguration.MissionOverride;
            if (missionOverride == null)
            {
                return selectedMissionId;
            }

            if (!_loadedMissionDefinitionRepository.TryGetAsset(missionOverride.MissionId, out _))
            {
                Debug.LogWarning(
                    $"[{nameof(InGameMissionInitializer)}] 指定されたミッションがミッションの一覧にないため、選ばれたミッションを遊びます。"
                    + $" 指定されたMissionId: {missionOverride.MissionId.Value}",
                    this);
                return selectedMissionId;
            }

            return missionOverride.MissionId;
        }

        /// <summary>
        ///     攻撃を拍子の攻撃とJust攻撃に分ける判定を作ります。
        ///     <para>
        ///         時計型のリズムUIを切り替えるステップがあるミッションだけ、時計の状態を作り、
        ///         時計を出している間は曲の小節の目印で判定するものを使います。それ以外は通常の間隔の判定です。
        ///     </para>
        /// </summary>
        /// <param name="definition"> 遊ぶミッションの定義です。 </param>
        private void BuildAttackActionClassifier(MissionDefinition definition)
        {
            IAttackActionClassifier intervalClassifier = new IntervalAttackActionClassifier();
            _attackActionClassifier = intervalClassifier;
            _rhythmClockState = null;
            if (!UsesRhythmClock(definition))
            {
                return;
            }

            MusicSyncModuleContainer musicSyncModuleContainer = ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            if (musicSyncModuleContainer?.MusicSyncState == null
                || musicSyncModuleContainer.MusicSyncService?.RhythmJudgmentDefinition == null)
            {
                Debug.LogWarning(
                    $"[{nameof(InGameMissionInitializer)}] 音楽同期を取得できないため、時計型のリズムUIを使わずに進めます。",
                    this);
                return;
            }

            _rhythmClockState = new RhythmClockState(
                musicSyncModuleContainer.MusicSyncState,
                musicSyncModuleContainer.MusicSyncService.RhythmJudgmentDefinition);
            _attackActionClassifier = new RhythmClockAttackActionClassifier(_rhythmClockState, intervalClassifier);
        }

        /// <summary>
        ///     メトロノーム型のリズムUIに合わせて攻撃を判定する処理を作ります。
        /// </summary>
        /// <returns> 作った判定です。UIを使わないミッションや、選択中のステージが無い場合はnullです。 </returns>
        private IAttackRhythmJudge CreateRhythmClockAttackJudge()
        {
            if (_rhythmClockState == null
                || !Partitura.TryGet(out SelectedBattleStageState selectedBattleStageState))
            {
                return null;
            }

            return new RhythmClockAttackJudge(
                _rhythmClockState,
                () => TutorialAttackTargetQuery.GetTargetBeatCount(
                    selectedBattleStageState,
                    Partitura.TryGet(out MissionRuntimeService mission) ? mission : null));
        }

        /// <summary>
        ///     ミッションに、時計型のリズムUIを切り替えるステップ進入時アクションがあるか調べます。
        /// </summary>
        /// <param name="definition"> 調べるミッションの定義です。 </param>
        /// <returns> 時計型のリズムUIを切り替えるアクションがある場合はtrue。 </returns>
        private static bool UsesRhythmClock(MissionDefinition definition)
        {
            ObjectiveSequenceClearCondition sequence = definition?.ClearCondition;
            if (sequence == null)
            {
                return false;
            }

            for (int i = 0; i < sequence.StepCount; i++)
            {
                ObjectiveSequenceStep step = sequence.GetStep(i);
                if (step == null)
                {
                    continue;
                }

                for (int j = 0; j < step.EntryActions.Count; j++)
                {
                    if (step.EntryActions[j] is SetRhythmClockStepEntryAction)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
