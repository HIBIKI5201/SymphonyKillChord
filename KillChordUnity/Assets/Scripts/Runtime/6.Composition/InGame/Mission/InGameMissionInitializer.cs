using KillChord.Runtime.Adaptor;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Enemy;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Skill;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.InfraStructure.OutGame.Scenario;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View;
using KillChord.Runtime.View.InGame.Combo;
using KillChord.Runtime.View.InGame.Mission;
using KillChord.Runtime.View.OutGame.Scenario;
using KillChord.Runtime.View.Persistent.Voice;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using KillChord.Runtime.Adaptor.InGame.Combo;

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
                    ClassifierAssembler.ResolvePlayMissionId(
                        selectedMissionState.CurrentMissionId, PlayConfiguration.MissionOverride, _loadedMissionDefinitionRepository),
                    _loadedEnemyMissionKeyRepository,
                    out _resolvedMissionDefinition))
            {
                Debug.LogError(
                    $"[{nameof(InGameMissionInitializer)}] ミッションIDに対応する定義が見つかりません。",
                    this);
                return false;
            }

            // シナリオを再生するミッションの場合だけ、シナリオ用のアセットを読み込む。
            if (!ScenarioPlaybackAssembler.RequiresScenarioPlayback(_resolvedMissionDefinition))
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
            if (!ScenarioPlaybackAssembler.TryBuildScenarioPlayback(
                    _resolvedMissionDefinition, _loadedBackgroundCatalog, _loadedAnimationCatalog, _loadedPortraitCatalog, _loadedScenarioSettings))
            {
                return false;
            }

            if (!TryInitialize(out MissionRuntimeService missionRuntimeService))
            {
                return false;
            }

            // 目標ステップで個別に隠すUIの状態は、どのミッションでも用意する。UIの初期化で表示に結合する。
            _hudVisibilityState = new MissionHudVisibilityState();
            _moduleContainer = ClassifierAssembler.TryBuildModuleContainer(
                missionRuntimeService, _hudVisibilityState, out _);
            if (_moduleContainer == null)
            {
                return false;
            }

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
            PopupAndFeedbackAssembler.DisposeTutorialFeedback();

            if (!ClassifierAssembler.TryResolveReadyModules(
                    out PlayerModuleContainer playerModuleContainer,
                    out SkillModuleContainer skillModuleContainer,
                    out MusicSyncModuleContainer musicSyncModuleContainer,
                    out TargetSystemController targetSystemController))
            {
                return false;
            }

            // メトロノーム型のリズムUIを使うミッションでは、攻撃そのものを振り子の位置で判定する。
            // 使わないミッションではnullを渡し、前のミッションの判定を残さない。
            playerModuleContainer.PlayerAttackController.SetRhythmJudge(ClassifierAssembler.CreateRhythmClockAttackJudge());

            // プレイヤーの行動をミッションの進行へ記録するコントローラーを作る。
            _recorderController = ClassifierAssembler.CreateAndBindRecorderController(
                _moduleContainer,
                _comboHudPresenter,
                playerModuleContainer,
                skillModuleContainer,
                targetSystemController,
                musicSyncModuleContainer);

            // ステップのポップアップと、ミッション中のプレイヤーのバフを制御するコントローラーを作る。
            PopupAndFeedbackAssembler.TryCreatePopupController(
                _moduleContainer.MissionRuntimeService,
                _moduleContainer.MissionEventController,
                _moduleContainer.MissionRuntimeService.MissionDefinition.ClearCondition,
                playerModuleContainer.InputSuppressionState);
            _playerBuffController = ClassifierAssembler.CreatePlayerBuffController(_moduleContainer, playerModuleContainer);

            // ステップ開始時のアクションを実行する処理を用意する。会話がある場合は会話の処理も加える。
            EnemyModuleContainer enemyModuleContainer = ServiceLookup.GetOrNull<EnemyModuleContainer>();
            List<IMissionStepEntryActionExecutor> entryActionExecutors = ClassifierAssembler.BuildStepEntryActionExecutors(
                playerModuleContainer, enemyModuleContainer, _missionVoiceSource, _hudVisibilityState);
            if (!ScenarioPlaybackAssembler.TryInitializeDialogue(_resolvedMissionDefinition, _moduleContainer, entryActionExecutors))
            {
                return false;
            }

            _stepEntryActionController = ClassifierAssembler.CreateStepEntryActionController(_moduleContainer, entryActionExecutors);

            // シナリオを再生するミッションの場合は、シナリオの制御を初期化する。
            if (_scenarioPlaybackAssembler?.ScenarioUsecase != null
                && !_scenarioPlaybackAssembler.TryInitializeMissionScenarioController(_moduleContainer))
            {
                return false;
            }

            PopupAndFeedbackAssembler.InitializeTutorialFeedback(playerModuleContainer, ClassifierAssembler.AttackActionClassifier);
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
            if (!ClassifierAssembler.ValidateReferences(_missionHudView, _missionLoopView, _comboHudView))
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

            // ミッションの進行を管理するサービスと、HUD・イベント・コンボ表示を作る。
            missionRuntimeService = ClassifierAssembler.TryBuildRuntimeAndViews(
                _resolvedMissionDefinition,
                _missionHudView,
                _missionLoopView,
                _comboHudView,
                _comboVisibleCount,
                out _comboHudPresenter);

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
            _popupAndFeedbackAssembler?.DisposeTutorialFeedback();
            _recorderController?.Dispose();
            _popupAndFeedbackAssembler?.DisposePopup();
            _playerBuffController?.Dispose();
            _stepEntryActionController?.Dispose();
            _scenarioPlaybackAssembler?.Shutdown();
            _scenarioPlaybackAssembler = null;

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

            // 登録したコンテナを解除する。
            if (!_isModuleRegistered)
            {
                return;
            }

            Partitura.Unregister<MissionModuleContainer>();
            _moduleContainer = null;
            _classifierAssembler = null;
            _isModuleRegistered = false;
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
        private MissionHudVisibilityState _hudVisibilityState;
        private MissionProgressRecorderController _recorderController;
        private MissionPlayerBuffController _playerBuffController;
        private MissionStepEntryActionController _stepEntryActionController;
        private ComboHudPresenter _comboHudPresenter;
        private MissionDefinitionRepository _loadedMissionDefinitionRepository;
        private EnemyMissionKeyRepository _loadedEnemyMissionKeyRepository;
        private MissionDefinition _resolvedMissionDefinition;
        private BackgroundCatalogAsset _loadedBackgroundCatalog;
        private AnimationCatalogAsset _loadedAnimationCatalog;
        private PortraitCatalogAsset _loadedPortraitCatalog;
        private ScenarioSettingsAsset _loadedScenarioSettings;
        private MissionScenarioPlaybackAssembler _scenarioPlaybackAssembler;
        private MissionPopupAndFeedbackAssembler _popupAndFeedbackAssembler;
        private MissionClassifierAssembler _classifierAssembler;

        /// <summary>
        ///     会話・シナリオ再生の構築を担うAssemblerです。未構築の場合はInspector参照から構築します。
        /// </summary>
        private MissionScenarioPlaybackAssembler ScenarioPlaybackAssembler =>
            _scenarioPlaybackAssembler ??= new MissionScenarioPlaybackAssembler(
                this,
                _missionDialogueView,
                _missionVoiceSource,
                _scenarioRoot,
                _scenarioView,
                _scenarioInputView,
                _backgroundCatalogKey,
                _animationCatalogKey,
                _portraitCatalogKey,
                _scenarioSettingsKey);

        /// <summary>
        ///     チュートリアルフィードバックと説明ポップアップの構築を担うAssemblerです。未構築の場合はInspector参照から構築します。
        /// </summary>
        private MissionPopupAndFeedbackAssembler PopupAndFeedbackAssembler =>
            _popupAndFeedbackAssembler ??= new MissionPopupAndFeedbackAssembler(
                this,
                _missionStepPopupView,
                _tutorialAttackFeedbackView,
                _popupInputSuppressionDuration);

        /// <summary>
        ///     ミッションID解決、攻撃判定の分類、実行サービスとHUDの構築を担うAssemblerです。未構築の場合はここで構築します。
        /// </summary>
        private MissionClassifierAssembler ClassifierAssembler =>
            _classifierAssembler ??= new MissionClassifierAssembler(this);

        /// <summary>
        ///     チュートリアルのフィードバックを破棄し、登録したサービスを解除する。
        /// </summary>
        private void OnDestroy()
        {
            _popupAndFeedbackAssembler?.DisposeTutorialFeedback();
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
    }
}
