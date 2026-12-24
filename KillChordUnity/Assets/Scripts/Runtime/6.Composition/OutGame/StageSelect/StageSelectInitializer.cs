using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Adaptor.OutGame.Sortie;
using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Application.OutGame.StageSelect;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.InGame.Skill.SkillUI;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.StageSelect;
using SymphonyFramework.ManuscriptModule;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.StageSelect
{
    /// <summary> ステージ選択画面の依存を解決するクラス。StageTreeから作戦画面のノードと接続線を生成して各機能を紐付ける。 </summary>
    [AddComponentMenu("KillChord/Initializer/StageSelect/StageSelectInitializer")]
    public sealed class StageSelectInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(StageSelectInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 110;

        /// <summary> ステージ詳細画面のルート要素名。 </summary>
        private const string DETAIL_SCREEN_NAME = "StageDetailContainer";

        [SerializeField, Tooltip("ステージ選択画面のUIDocumentです。")]
        private UIDocument _uiDocument;

        [SerializeField, SourceDataAddress, Tooltip("ステージツリー定義アセットの Addressables キーです。")]
        private string _stageTreeAssetKey;

        [SerializeField, SourceDataAddress, Tooltip("ミッション定義リポジトリの Addressables キーです。")]
        private string _missionDefinitionRepositoryKey;

        [SerializeField, SourceDataAddress, Tooltip("敵Wave定義リポジトリの Addressables キーです。バトルシーン名の解決に使用します。")]
        private string _enemyWaveDefinitionRepositoryKey = "EnemyWaveDefinitionRepository";

        [SerializeField, SourceDataAddress, Tooltip("装備スキルのアイコン解決に使う SkillRepository の Addressables キーです。読み込みに失敗してもアイコンなしで続行します。")]
        private string _skillRepositoryKey = "OutGameSkillRepository";

        [SerializeField, Tooltip("サブミッション達成済みを表す星アイコンです。")]
        private Sprite _achievedStarSprite;

        [SerializeField, Tooltip("サブミッション未達成を表す星アイコンです。")]
        private Sprite _unachievedStarSprite;

        [SerializeField, Tooltip("装備スキルの発動コマンド表示に使う菱形(六角形)の形状スプライトです。")]
        private Sprite _hexagonSprite;

        [SerializeField, Tooltip("発動コマンドの配色に使う設定です。インゲームのスキル入力進行UIと同じアセットを指定してください。")]
        private SkillInputProgressUIConfig _skillBeatVisualConfig;

        private OutGameUIEvent _outGameUIEvent;
        private StageTree _stageTree;
        private StageSelectController _stageSelectController;
        private StageDetailScreenView _detailScreenView;
        private StageSelectNodeDisplayAssembler _nodeDisplayAssembler;
        private CancellationTokenSource _cts;
        private bool _isInitialized;
        private OutGameSortieController _outGameSortieController;
        private OutGameMissionSelectController _missionSelectController;
        private string _currentSceneName;
        private StageSelectFlowCoordinator _flowCoordinator;
        private StageNodeUnlockFlow _unlockFlow;
        private SelectedScenarioState _selectedScenarioState;
        private SelectedBattleStageState _selectedBattleStageState;
        private SelectedMissionState _selectedMissionState;
        private PendingNodeTransitionState _pendingNodeTransitionState;
        private BattleSortieSelectionService _battleSortieSelectionService;
        private StageTreeAsset _loadedStageTreeAsset;
        private MissionDefinitionRepository _loadedMissionDefinitionRepository;
        private EnemyWaveDefinitionRepository _loadedEnemyWaveDefinitionRepository;
        private SkillRepository _loadedSkillRepository;
        private SaveData _loadedSaveData;
        private SubMissionAchievementResolver _subMissionAchievementResolver;
        private StageMapView _stageMapView;
        private bool _isSubscribed;
        private VisualElement _rootVisualElement;
        private VisualElement _detailScreenRoot;
        private Button _settingShortcutButton;
        private IDisposable _settingShortcutButtonActivation;
        private StageSelectModuleContainer _moduleContainer;
        private bool _isModuleContainerRegistered;
        private IStageLockPolicy _stageLockPolicy;
        private StageSelectFlowAssembler _flowAssembler;
        private StageSelectWiringAssembler _wiringAssembler;

        /// <summary> 単体で実行できる初期化を行います。 </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Init()
        {
            _currentSceneName = gameObject.scene.name;
            return true;
        }

        /// <summary> ステージツリー定義をロードします。 </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            // 初期化の中断とこのモジュールの破棄の、どちらでもロードを止める。
            using CancellationTokenSource linkedCts = CreateLinkedCancellationTokenSource(cancellationToken);
            CancellationToken loadToken = linkedCts.Token;
            // LoadAssetAsyncはキー未設定・ロード失敗のいずれでも例外を投げるため、nullチェックだけでは検出できない。
            try
            {
                _loadedStageTreeAsset =
                    await _stageTreeAssetKey.LoadAssetAsync<StageTreeAsset>(this, loadToken);
                _loadedMissionDefinitionRepository =
                    await _missionDefinitionRepositoryKey.LoadAssetAsync<MissionDefinitionRepository>(this, loadToken);
                _loadedEnemyWaveDefinitionRepository =
                    await _enemyWaveDefinitionRepositoryKey.LoadAssetAsync<EnemyWaveDefinitionRepository>(this, loadToken);
            }
            catch (OperationCanceledException)
            {
                ReleaseLoadedResources();
                throw;
            }
            catch (Exception exception)
            {
                string failedKey = _loadedStageTreeAsset == null
                    ? _stageTreeAssetKey
                    : _loadedMissionDefinitionRepository == null
                        ? _missionDefinitionRepositoryKey
                        : _enemyWaveDefinitionRepositoryKey;
                Debug.LogError(
                    $"[{nameof(StageSelectInitializer)}] ステージ選択リソースのロードに失敗しました。"
                        + $" Key: {failedKey} / {exception}",
                    this);
                ReleaseLoadedResources();
                return false;
            }

            if (_loadedStageTreeAsset == null
                || _loadedMissionDefinitionRepository == null
                || _loadedEnemyWaveDefinitionRepository == null)
            {
                Debug.LogError(
                    $"[{nameof(StageSelectInitializer)}] ステージ選択リソースを解決できませんでした。"
                        + $" {nameof(StageTreeAsset)}: {_stageTreeAssetKey},"
                        + $" {nameof(MissionDefinitionRepository)}: {_missionDefinitionRepositoryKey},"
                        + $" {nameof(EnemyWaveDefinitionRepository)}: {_enemyWaveDefinitionRepositoryKey}",
                    this);
                ReleaseLoadedResources();
                return false;
            }

            _loadedSaveData = Manuscript.IsLoaded<SaveData>()
                ? Manuscript.Get<SaveData>()
                : await Manuscript.LoadAsync<SaveData>(loadToken);
            if (_loadedSaveData == null)
            {
                Debug.LogError($"[{nameof(StageSelectInitializer)}] {nameof(SaveData)} が取得できませんでした。", this);
                ReleaseLoadedResources();
                return false;
            }

            // 装備スキルアイコン表示に使うだけの補助リソースのため、失敗してもアイコンなしで続行する。
            try
            {
                _loadedSkillRepository =
                    await _skillRepositoryKey.LoadAssetAsync<SkillRepository>(this, loadToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[{nameof(StageSelectInitializer)}] SkillRepositoryの読み込みに失敗しました。装備スキルアイコンなしで続行します。{exception.Message}",
                    this);
                _loadedSkillRepository = null;
            }

            return true;
        }

        /// <summary> システムを構築します。 </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            return Initialize();
        }

        /// <summary> 他モジュールとの結合を行います。 </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            Subscribe();
            _wiringAssembler.StartAutomaticTutorialFlowAfterLoading(_flowCoordinator);
            return _isInitialized;
        }

        /// <summary> ロード済みのAddressablesハンドルを解放します。 </summary>
        private void ReleaseLoadedResources()
        {
            _stageTreeAssetKey.ReleaseLoadedAsset(this);
            _loadedStageTreeAsset = null;
            _missionDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            _loadedMissionDefinitionRepository = null;
            _enemyWaveDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            _loadedEnemyWaveDefinitionRepository = null;
            if (_loadedSkillRepository != null)
            {
                _skillRepositoryKey.ReleaseLoadedAsset(this);
                _loadedSkillRepository = null;
            }
            _loadedSaveData = null;
        }

        /// <summary> システムを構築します。 </summary>
        private bool Initialize()
        {
            _selectedBattleStageState = StageSelectWiringAssembler.GetOrRegisterPersistentState<SelectedBattleStageState>();
            _selectedMissionState = StageSelectWiringAssembler.GetOrRegisterPersistentState<SelectedMissionState>();
            _pendingNodeTransitionState = StageSelectWiringAssembler.GetOrRegisterPersistentState<PendingNodeTransitionState>();

            _battleSortieSelectionService = BattleSortieSelectionStateResolver.CreateSelectionService();
            _missionSelectController = new OutGameMissionSelectController(_selectedMissionState);

            _wiringAssembler = new StageSelectWiringAssembler(this, () => _isInitialized, () => _isSubscribed, () => _cts.Token);

            if (!_wiringAssembler.TryResolveSharedServices(
                    this, out _outGameUIEvent, out _outGameSortieController, out _selectedScenarioState))
            {
                return false;
            }

            if (_loadedStageTreeAsset == null)
            {
                Debug.LogError($"[{nameof(StageSelectInitializer)}] StageTreeAsset が設定されていません。", this);
                return false;
            }

            if (!_wiringAssembler.TryResolveUiRoots(
                    _uiDocument, DETAIL_SCREEN_NAME, this, out _rootVisualElement, out _detailScreenRoot))
            {
                return false;
            }

            // --- Domain / Application 層 ---
            Partitura.TryGet(out _stageLockPolicy);
            _stageTree = _loadedStageTreeAsset.Create(_loadedEnemyWaveDefinitionRepository);
            (StageProgressService progressService, StageSelectOpenUseCase openUseCase) =
                _wiringAssembler.BuildApplicationLayer(_stageTree, _stageLockPolicy, _loadedSaveData);

            // --- View 層（詳細画面・ノード）---
            _detailScreenView = _wiringAssembler.BuildDetailScreenView(_detailScreenRoot, _outGameUIEvent);
            _nodeDisplayAssembler = _wiringAssembler.BuildNodeDisplayAssembler(
                _stageTree, _stageLockPolicy, _outGameUIEvent, _loadedSaveData, _loadedSkillRepository,
                _achievedStarSprite, _unachievedStarSprite, _hexagonSprite, _skillBeatVisualConfig,
                _detailScreenView, this);
            _settingShortcutButton = _wiringAssembler.ResolveSettingShortcutButton(_rootVisualElement);

            // --- View 層（接続線・作戦マップ）---
            if (!_wiringAssembler.TryBuildMapLayout(_stageTree, this, out var nodePositions))
            {
                return false;
            }

            if (!_wiringAssembler.TryBuildStageMapView(
                    _rootVisualElement, _unachievedStarSprite, _nodeDisplayAssembler, nodePositions, out _stageMapView))
            {
                return false;
            }

            // --- Adaptor 層 ---
            (_stageSelectController, _subMissionAchievementResolver) = _wiringAssembler.BuildControllers(
                _loadedMissionDefinitionRepository, _loadedSaveData, _stageLockPolicy,
                _stageTree, _detailScreenView, _nodeDisplayAssembler);

            _flowAssembler = _wiringAssembler.BuildFlowAssembler(
                _stageTree, _stageLockPolicy, _outGameUIEvent, _detailScreenView, _nodeDisplayAssembler,
                _stageMapView, _stageSelectController, _detailScreenRoot, _settingShortcutButton,
                _rootVisualElement, this, _currentSceneName, out _settingShortcutButtonActivation);

            (_flowCoordinator, _unlockFlow) = _wiringAssembler.BuildFlowCoordinatorAndUnlockFlow(
                _stageTree, _battleSortieSelectionService, _outGameSortieController, _selectedScenarioState,
                _selectedBattleStageState, _selectedMissionState, _pendingNodeTransitionState, _loadedSaveData,
                _currentSceneName, _flowAssembler, _stageLockPolicy, progressService, openUseCase,
                _nodeDisplayAssembler);

            if (!_wiringAssembler.TryRegisterModuleContainer(
                    _stageTree, _battleSortieSelectionService, _currentSceneName, _flowAssembler, this, out _moduleContainer))
            {
                _isModuleContainerRegistered = false;
                return false;
            }

            _isModuleContainerRegistered = true;
            _cts = new CancellationTokenSource();
            _isInitialized = true;
            return true;
        }

        /// <summary> 登録済みサービスやイベント購読を解除します。 </summary>
        public override void Shutdown()
        {
            // 購読を解除し、自身が登録したコンテナだけを解除する。
            _wiringAssembler?.ResetAutomaticTutorialFlow();
            Unsubscribe();
            _isSubscribed = false;
            if (_isModuleContainerRegistered
                && Partitura.TryGet(out StageSelectModuleContainer registeredContainer)
                && ReferenceEquals(registeredContainer, _moduleContainer))
            {
                Partitura.Unregister<StageSelectModuleContainer>();
            }

            _moduleContainer = null;
            _isModuleContainerRegistered = false;
            // 操作の登録と、背景・マップの設定を解除する。
            if (_rootVisualElement != null && _flowAssembler != null)
            {
                _rootVisualElement.UnregisterCallback<PointerDownEvent>(
                    _flowAssembler.HandleRootPointerDown, TrickleDown.TrickleDown);
                _rootVisualElement = null;
            }
            _detailScreenRoot = null;
            if (_settingShortcutButton != null)
            {
                _settingShortcutButtonActivation?.Dispose();
                _settingShortcutButtonActivation = null;
                _settingShortcutButton = null;
            }
            // 作戦マップの購読・スケジュール・要素を手放す。
            _stageMapView?.Dispose();
            _stageMapView = null;
            // 実行中の処理を止め、ノードのコンポーネントを破棄して、読み込んだアセットを解放する。
            _cts?.Cancel();
            _nodeDisplayAssembler?.DisposeNodeComponents();
            _nodeDisplayAssembler = null;
            _cts?.Dispose();
            _cts = null;
            ReleaseLoadedResources();
            _battleSortieSelectionService = null;
            _flowCoordinator = null;
            _unlockFlow = null;
            _flowAssembler = null;
            _wiringAssembler = null;
            _subMissionAchievementResolver = null;
            _stageLockPolicy = null;
            _isInitialized = false;
        }

        /// <summary> UIイベントを購読します。 </summary>
        private void Subscribe()
        {
            if (!_isInitialized || _outGameUIEvent == null || _isSubscribed) { return; }
            _outGameUIEvent.OnStageNodeSelected += _flowAssembler.HandleStageNodeSelected;
            _outGameUIEvent.OnStageDetailClosed += _flowAssembler.HandleStageDetailClosed;
            _outGameUIEvent.OnScreenClosed += _flowAssembler.HandleScreenClosed;
            _outGameUIEvent.OnStageCleared += _flowAssembler.HandleStageCleared;
            _outGameUIEvent.OnSortieRequested += _flowAssembler.HandleSortieRequested;
            _outGameUIEvent.OnStageSelectScreenCompleted += _flowAssembler.HandleStageSelectScreenCompleted;
            _isSubscribed = true;
        }

        /// <summary> UIイベントの購読を解除します。 </summary>
        private void Unsubscribe()
        {
            if (!_isInitialized || _outGameUIEvent == null || !_isSubscribed) { return; }
            _outGameUIEvent.OnStageNodeSelected -= _flowAssembler.HandleStageNodeSelected;
            _outGameUIEvent.OnStageDetailClosed -= _flowAssembler.HandleStageDetailClosed;
            _outGameUIEvent.OnScreenClosed -= _flowAssembler.HandleScreenClosed;
            _outGameUIEvent.OnStageCleared -= _flowAssembler.HandleStageCleared;
            _outGameUIEvent.OnSortieRequested -= _flowAssembler.HandleSortieRequested;
            _outGameUIEvent.OnStageSelectScreenCompleted -= _flowAssembler.HandleStageSelectScreenCompleted;
            _isSubscribed = false;
        }
    }
}
