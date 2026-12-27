using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Adaptor.OutGame.Sortie;
using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Application.OutGame.StageSelect;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.View.InGame.Skill.SkillUI;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.StageSelect;
using KillChord.Runtime.View.Persistent.Localization;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.StageSelect
{
    /// <summary> ステージ選択画面の、サービス解決からAdaptor層までの組み立てとチュートリアル自動遷移を行うクラス。 </summary>
    internal sealed class StageSelectWiringAssembler
    {
        /// <summary> 設定画面ショートカットボタン要素名。 </summary>
        private const string SETTING_SHORTCUT_BUTTON_NAME = "SettingShortcutButton";

        private readonly UnityEngine.Object _loggingContext;
        private readonly Func<bool> _isInitializedProvider;
        private readonly Func<bool> _isSubscribedProvider;
        private readonly Func<CancellationToken> _cancellationTokenProvider;
        private LoadingScreenController _loadingScreenController;
        private bool _isWaitingForLoadingCompleted;
        private bool _isAutomaticTutorialFlowStarted;
        private StageSelectFlowCoordinator _flowCoordinator;

        /// <summary> ログ出力コンテキストと、初期化・購読・キャンセル状態の参照方法を受け取って初期化します。 </summary>
        public StageSelectWiringAssembler(
            UnityEngine.Object loggingContext, Func<bool> isInitializedProvider,
            Func<bool> isSubscribedProvider, Func<CancellationToken> cancellationTokenProvider)
        {
            _loggingContext = loggingContext;
            _isInitializedProvider = isInitializedProvider;
            _isSubscribedProvider = isSubscribedProvider;
            _cancellationTokenProvider = cancellationTokenProvider;
        }

        /// <summary> OutGameを開いたロードが進行中かどうかです。 </summary>
        public bool IsLoadingScreenActive => _loadingScreenController != null && _loadingScreenController.IsLoading;

        /// <summary> Partituraに永続登録済みの状態を取得し、無ければ生成して登録します。 </summary>
        public static T GetOrRegisterPersistentState<T>() where T : class, new()
        {
            if (!Partitura.TryGet(out T state))
            {
                state = new T();
                Partitura.Register(state, LifetimeEnum.Persistent);
            }
            return state;
        }

        /// <summary> UI・進行に必要な共有サービスをPartituraから解決します。 </summary>
        public bool TryResolveSharedServices(
            UnityEngine.Object owner, out OutGameUIEvent outGameUIEvent,
            out OutGameSortieController outGameSortieController, out SelectedScenarioState selectedScenarioState)
        {
            outGameUIEvent = ServiceLookup.GetOrNull<OutGameUIEvent>();
            if (outGameUIEvent == null)
            {
                Debug.LogError($"[{nameof(StageSelectWiringAssembler)}] OutGameUIEvent が取得できませんでした。", owner);
                outGameSortieController = null;
                selectedScenarioState = null;
                return false;
            }
            outGameSortieController = ServiceLookup.GetOrNull<OutGameSortieController>();
            if (outGameSortieController == null)
            {
                Debug.LogError($"[{nameof(StageSelectWiringAssembler)}] OutGameSortieController が取得できませんでした。", owner);
                selectedScenarioState = null;
                return false;
            }
            selectedScenarioState = ServiceLookup.GetOrNull<SelectedScenarioState>();
            if (selectedScenarioState == null)
            {
                Debug.LogError($"[{nameof(StageSelectWiringAssembler)}] SelectedScenarioState が取得できませんでした。", owner);
                return false;
            }
            return true;
        }

        /// <summary> ステージ選択画面のUI Toolkitルート要素を解決します。 </summary>
        public bool TryResolveUiRoots(
            UIDocument uiDocument, string detailScreenName, UnityEngine.Object owner,
            out VisualElement root, out VisualElement detailScreenRoot)
        {
            if (uiDocument == null)
            {
                Debug.LogError($"[{nameof(StageSelectWiringAssembler)}] UIDocument が設定されていません。", owner);
                root = null;
                detailScreenRoot = null;
                return false;
            }
            root = uiDocument.rootVisualElement;
            detailScreenRoot = root.Q<VisualElement>(detailScreenName);
            if (detailScreenRoot == null)
            {
                Debug.LogError($"[{nameof(StageSelectWiringAssembler)}] {detailScreenName} が見つかりませんでした。", owner);
                return false;
            }
            return true;
        }

        /// <summary> StageProgressServiceとStageSelectOpenUseCaseを構築し、保存済みのクリア状態を反映します。 </summary>
        public (StageProgressService ProgressService, StageSelectOpenUseCase OpenUseCase) BuildApplicationLayer(
            StageTree stageTree, IStageLockPolicy stageLockPolicy, SaveData saveData)
        {
            var progressService = new StageProgressService(stageTree, stageLockPolicy);
            IStageClearRepository clearRepository = new SaveDataClearStageRepository(saveData.StageProgress);
            var openUseCase = new StageSelectOpenUseCase(stageTree, progressService, clearRepository);
            openUseCase.ApplySavedClearedStages();
            return (progressService, openUseCase);
        }

        /// <summary> ステージ詳細画面のViewを構築します。 </summary>
        public StageDetailScreenView BuildDetailScreenView(VisualElement detailScreenRoot, OutGameUIEvent outGameUIEvent)
        {
            var detailScreenView = new StageDetailScreenView(detailScreenRoot, outGameUIEvent);
            detailScreenView.HideImmediately();
            return detailScreenView;
        }

        /// <summary> ノード・接続線・星表示の組み立て役を構築します。 </summary>
        public StageSelectNodeDisplayAssembler BuildNodeDisplayAssembler(
            StageTree stageTree, IStageLockPolicy stageLockPolicy, OutGameUIEvent outGameUIEvent, SaveData saveData,
            SkillRepository skillRepository, Sprite achievedStarSprite, Sprite unachievedStarSprite,
            Sprite hexagonSprite, SkillInputProgressUIConfig skillBeatVisualConfig,
            StageDetailScreenView detailScreenView, MonoBehaviour owner)
        {
            var nodeDisplayAssembler = new StageSelectNodeDisplayAssembler(
                stageTree, stageLockPolicy, outGameUIEvent, saveData, skillRepository,
                achievedStarSprite, unachievedStarSprite, hexagonSprite, skillBeatVisualConfig,
                detailScreenView, owner);
            nodeDisplayAssembler.UpdateEquippedSkillDisplay();
            return nodeDisplayAssembler;
        }

        /// <summary> 設定画面ショートカットボタンを取得し、コントローラー操作可能にします。 </summary>
        public Button ResolveSettingShortcutButton(VisualElement root)
        {
            Button settingShortcutButton = root.Q<Button>(SETTING_SHORTCUT_BUTTON_NAME);
            if (settingShortcutButton != null)
            {
                settingShortcutButton.MakeNavigable();
            }
            return settingShortcutButton;
        }

        /// <summary> 作戦マップのノード配置を計算します。 </summary>
        public bool TryBuildMapLayout(
            StageTree stageTree, UnityEngine.Object owner,
            out IReadOnlyDictionary<StageId, StageMapNodePosition> nodePositions)
        {
            var layoutBuilder = new StageMapLayoutBuilder();
            try
            {
                nodePositions = layoutBuilder.Build(stageTree, out int rootCount);
#if UNITY_EDITOR
                if (rootCount > 1)
                {
                    Debug.LogWarning(
                        $"[{nameof(StageSelectWiringAssembler)}] 起点ステージが{rootCount}個あります。作戦画面の左端に複数配置します。",
                        owner);
                }
#endif
                return true;
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogError($"[{nameof(StageSelectWiringAssembler)}] {exception.Message}", owner);
                nodePositions = null;
                return false;
            }
        }

        /// <summary> 作戦マップのViewを構築し、ノード・接続線を配置します。 </summary>
        public bool TryBuildStageMapView(
            VisualElement root, Sprite unachievedStarSprite, StageSelectNodeDisplayAssembler nodeDisplayAssembler,
            IReadOnlyDictionary<StageId, StageMapNodePosition> nodePositions, out StageMapView stageMapView)
        {
            stageMapView = new StageMapView(root, unachievedStarSprite);
            nodeDisplayAssembler.SetStageMapView(stageMapView);
            if (!stageMapView.TryBuild(
                    nodeDisplayAssembler.CreateNodeDisplays(nodePositions),
                    nodeDisplayAssembler.CreateConnectionDisplays()))
            {
                return false;
            }
            nodeDisplayAssembler.BuildNodeComponents();
            return true;
        }

        /// <summary> Adaptor 層のコントローラーを構築します。 </summary>
        public (StageSelectController Controller, SubMissionAchievementResolver Resolver) BuildControllers(
            MissionDefinitionRepository missionDefinitionRepository, SaveData saveData,
            IStageLockPolicy stageLockPolicy, StageTree stageTree,
            StageDetailScreenView detailScreenView, StageSelectNodeDisplayAssembler nodeDisplayAssembler)
        {
            var subMissionAchievementResolver = new SubMissionAchievementResolver(
                missionDefinitionRepository, saveData.StageProgress);
            nodeDisplayAssembler.SetSubMissionAchievementResolver(subMissionAchievementResolver);
            var detailPresenter = new StageDetailPresenter(
                detailScreenView, missionDefinitionRepository, subMissionAchievementResolver,
                saveData, stageLockPolicy, new MasterTextProvider());
            var stageSelectController = new StageSelectController(
                stageTree, detailPresenter, detailScreenView, stageLockPolicy);
            return (stageSelectController, subMissionAchievementResolver);
        }

        /// <summary> 操作イベントの組み立て役を構築し、画面要素へ入力コールバックを登録します。 </summary>
        public StageSelectFlowAssembler BuildFlowAssembler(
            StageTree stageTree, IStageLockPolicy stageLockPolicy, OutGameUIEvent outGameUIEvent,
            StageDetailScreenView detailScreenView, StageSelectNodeDisplayAssembler nodeDisplayAssembler,
            StageMapView stageMapView, StageSelectController stageSelectController, VisualElement detailScreenRoot,
            Button settingShortcutButton, VisualElement root, MonoBehaviour owner, string currentSceneName,
            out IDisposable settingShortcutButtonActivation)
        {
            var flowAssembler = new StageSelectFlowAssembler(
                stageTree, stageLockPolicy, outGameUIEvent, detailScreenView, nodeDisplayAssembler,
                stageMapView, stageSelectController, detailScreenRoot, settingShortcutButton,
                _isInitializedProvider, _isSubscribedProvider, () => IsLoadingScreenActive,
                _cancellationTokenProvider, owner, currentSceneName);
            root.RegisterCallback<PointerDownEvent>(flowAssembler.HandleRootPointerDown, TrickleDown.TrickleDown);

            // Button.clicked/ClickEventは決定操作(NavigationSubmitEvent)には反応しないため、RegisterActivation()で統合する。
            settingShortcutButtonActivation = settingShortcutButton != null
                ? settingShortcutButton.RegisterActivation(flowAssembler.HandleSettingShortcutButtonActivationHandler)
                : null;
            return flowAssembler;
        }

        /// <summary> 進行フローとステージ解放フローを構築し、操作の組み立て役へ結び付けます。 </summary>
        public (StageSelectFlowCoordinator FlowCoordinator, StageNodeUnlockFlow UnlockFlow) BuildFlowCoordinatorAndUnlockFlow(
            StageTree stageTree, BattleSortieSelectionService battleSortieSelectionService,
            OutGameSortieController outGameSortieController, SelectedScenarioState selectedScenarioState,
            SelectedBattleStageState selectedBattleStageState, SelectedMissionState selectedMissionState,
            PendingNodeTransitionState pendingNodeTransitionState, SaveData saveData, string currentSceneName,
            StageSelectFlowAssembler flowAssembler, IStageLockPolicy stageLockPolicy,
            StageProgressService progressService, StageSelectOpenUseCase openUseCase,
            StageSelectNodeDisplayAssembler nodeDisplayAssembler)
        {
            var flowCoordinator = new StageSelectFlowCoordinator(
                stageTree, battleSortieSelectionService, outGameSortieController, selectedScenarioState,
                selectedBattleStageState, selectedMissionState, pendingNodeTransitionState, saveData,
                currentSceneName, flowAssembler.IsExternallyBlocked, stageLockPolicy);
            var unlockFlow = new StageNodeUnlockFlow(
                stageTree, progressService, openUseCase, nodeDisplayAssembler.NodePresenterMap,
                nodeDisplayAssembler.UpdateInitialStageFocus, stageLockPolicy);
            flowAssembler.AttachFlowServices(flowCoordinator, unlockFlow);
            return (flowCoordinator, unlockFlow);
        }

        /// <summary> StageSelectModuleContainerを構築してPartituraへ登録します。 </summary>
        public bool TryRegisterModuleContainer(
            StageTree stageTree, BattleSortieSelectionService battleSortieSelectionService, string currentSceneName,
            StageSelectFlowAssembler flowAssembler, UnityEngine.Object owner,
            out StageSelectModuleContainer moduleContainer)
        {
            moduleContainer = new StageSelectModuleContainer(
                stageTree, battleSortieSelectionService, currentSceneName, flowAssembler.TryForceBattleSortie);
            if (!Partitura.Register(moduleContainer, LifetimeEnum.Persistent))
            {
                Debug.LogError(
                    $"[{nameof(StageSelectWiringAssembler)}] {nameof(StageSelectModuleContainer)} を登録できませんでした。", owner);
                return false;
            }
            return true;
        }

        /// <summary> OutGameを開いたロードが完了してからチュートリアルの自動遷移を開始します。 </summary>
        public void StartAutomaticTutorialFlowAfterLoading(StageSelectFlowCoordinator flowCoordinator)
        {
            _flowCoordinator = flowCoordinator;
            if (!Partitura.TryGet(out _loadingScreenController) || !_loadingScreenController.IsLoading)
            {
                _ = ExecuteAutomaticTutorialFlowAsync();
                return;
            }
            _loadingScreenController.OnLoadingCompleted += HandleLoadingCompleted;
            _isWaitingForLoadingCompleted = true;

            // 状態確認とイベント購読の間にロードが完了した場合にも開始を取りこぼさない。
            if (!_loadingScreenController.IsLoading)
            {
                UnsubscribeLoadingCompleted();
                _ = ExecuteAutomaticTutorialFlowAsync();
            }
        }

        /// <summary> チュートリアル自動遷移の購読と状態を解除します。 </summary>
        public void ResetAutomaticTutorialFlow()
        {
            UnsubscribeLoadingCompleted();
            _loadingScreenController = null;
            _isAutomaticTutorialFlowStarted = false;
            _flowCoordinator = null;
        }

        /// <summary> OutGameを開いたロードの完了通知を受け取ります。 </summary>
        private void HandleLoadingCompleted(bool isSuccess)
        {
            UnsubscribeLoadingCompleted();
            if (isSuccess)
            {
                _ = ExecuteAutomaticTutorialFlowAsync();
            }
        }

        /// <summary> ロード完了イベントの購読を解除します。 </summary>
        private void UnsubscribeLoadingCompleted()
        {
            if (!_isWaitingForLoadingCompleted || _loadingScreenController == null)
            {
                return;
            }
            _loadingScreenController.OnLoadingCompleted -= HandleLoadingCompleted;
            _isWaitingForLoadingCompleted = false;
        }

        /// <summary> 保存状態に応じたチュートリアルの自動処理を一つずつ実行します。 </summary>
        private async UniTask ExecuteAutomaticTutorialFlowAsync()
        {
            if (_isAutomaticTutorialFlowStarted)
            {
                return;
            }
            _isAutomaticTutorialFlowStarted = true;
            try
            {
                // OnLoadingCompletedの他の購読者が旧セッションの後処理を終えてから次のロードを開始する。
                CancellationToken cancellationToken = _cancellationTokenProvider();
                await UniTask.NextFrame(cancellationToken);
                if (!_isInitializedProvider())
                {
                    return;
                }

                // Title開始処理はOutGameロード完了後にTitleアンロードを続けて実行する。次のセッションの完了も待つ。
                if (_loadingScreenController != null && _loadingScreenController.IsLoading)
                {
                    _isAutomaticTutorialFlowStarted = false;
                    StartAutomaticTutorialFlowAfterLoading(_flowCoordinator);
                    return;
                }
                await _flowCoordinator.TryRunAutomaticTransitionAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, _loggingContext);
            }
        }
    }
}
