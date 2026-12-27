using KillChord.Runtime.Adaptor.OutGame.Skill;
using KillChord.Runtime.Adaptor.OutGame.SkillTree;
using KillChord.Runtime.Application.OutGame.SkillTree;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.SkillTree;
using KillChord.Runtime.Domain.OutGame.SkillTree.Entity;
using KillChord.Runtime.Domain.OutGame.SkillTree.ValueObject;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.InGame.Battle;
using KillChord.Runtime.InfraStructure.InGame.Character;
using KillChord.Runtime.InfraStructure.OutGame.Skill;
using KillChord.Runtime.InfraStructure.OutGame.SkillTree;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.View.InGame.Skill.SkillUI;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.SkillTree;
using KillChord.Runtime.View.Persistent.Localization;
using SymphonyFramework.PartituraModule;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace KillChord.Runtime.Composition.OutGame.SkillTree
{
    /// <summary>
    ///     スキルツリー画面のUI要素取得、View・Presenter・Controllerの配線、および破棄を組み立てるクラス。
    /// </summary>
    internal sealed class SkillTreeWiringAssembler
    {
        private const string E_NAME_SKILL_TREE_SCREEN_ROOT = "SkillTreeScreenRoot";
        private const string E_NAME_SKILL_DETAIL = "SkillDetail";
        private const string E_NAME_UNLOCK_CONFIRM_BOX = "UnlockConfirmBox";
        private const string E_NAME_PLAYER_STATUS = "PlayerStatus";
        private const string E_NAME_PREVIEW_VIDEO_CONTAINER = "PreviewVideoContainer";
        private const string E_NAME_PREVIEW_VIDEO = "PreviewVideo";
        private const string E_NAME_CURRENT_POINTS_LABEL = "Points";
        private const string E_NAME_TOP_BAR_BACKGROUND = "TopBarBackground";
        private const string E_NAME_BACK_BUTTON = "BackButton";
        private const string E_NAME_SETTING_SHORTCUT_BUTTON = "SettingShortcutButton";
        private const string E_NAME_POINTS_ROW = "PointsRow";
        private const float DEFAULT_CRITICAL_DAMAGE_MULTIPLIER = 1f;
        private const float DEFAULT_AREA_ATTACK_RANGE = 1f;

        private readonly UnityEngine.Object _logContext;

        private VisualElement _rootElement;
        private VisualElement _screenScope;
        private VisualElement _skillDetailRoot;
        private VisualElement _unlockConfirmBoxRoot;
        private VisualElement _topBarBackgroundRoot;
        private VisualElement _backButtonRoot;
        private VisualElement _settingShortcutButtonRoot;
        private VisualElement _resetButtonRoot;
        private VisualElement _pointsRowRoot;
        private VisualElement _playerStatusRoot;
        private VisualElement _previewVideoContainerRoot;
        private VisualElement _previewVideoRoot;
        private Label _currentPointsLabel;
        private SkillTreeScreenView _skillTreeScreenView;
        private SkillDetailScreenView _skillDetailScreenView;
        private PlayerStatusScreenView _playerStatusScreenView;
        private PreviewVideoScreenView _previewVideoScreenView;
        private SkillTreeResetDialogView _skillTreeResetDialogView;
        private UnlockConfirmDialogView _unlockConfirmDialogView;
        private SkillTreeViewportView _skillTreeViewportView;
        private SkillTreeNavigationView _navigationView;
        private SkillTreeUnlockPerformanceView _unlockPerformanceView;
        private SkillTreeController _skillTreeController;
        private SkillTreeService _skillTreeService;
        private SkillDetailPresenter _skillDetailPresenter;
        private PlayerStatusPresenter _playerStatusPresenter;
        private SkillTreeFocusPresenter _skillTreeFocusPresenter;
        private RenderTexture _renderTexture;
        private Dictionary<int, VideoClip> _skillPreviewVideos;
        private Dictionary<StatusBonusEffectKind, Sprite> _statusBonusEffectIcons;
        private Dictionary<SkillType, Sprite> _skillGenreIcons;
        private Dictionary<int, Color> _skillBeatColors;

        /// <summary>
        ///     ログ出力のコンテキストを指定して生成します。
        /// </summary>
        /// <param name="logContext"> ログに紐づける Unity オブジェクト。 </param>
        public SkillTreeWiringAssembler(UnityEngine.Object logContext)
        {
            _logContext = logContext;
        }

        /// <summary>
        ///     UI要素の検証からView・Presenter・Controllerの生成と各種バインドまでを構築します。
        /// </summary>
        /// <returns> 構築に成功した場合はtrue。 </returns>
        public bool TryBuild(
            UIDocument uiDocument, VideoPlayer videoPlayer, CharacterDefinitionAsset playerData, Sprite comboHexIcon,
            SkillNodeDataRepository skillNodeDataRepo, SkillNodeBindRepository skillNodeBindRepo,
            SkillNodePhaseBindDataRepository skillNodePhaseBindRepo,
            StatusBonusEffectIconCatalogAsset statusBonusEffectIconCatalog, SkillRepository skillRepository,
            SkillGenreIconCatalogAsset skillGenreIconCatalog, SkillInputProgressUIConfig skillInputProgressUIConfig,
            SkillUnlockData skillUnlockData, int researchPoint, IReadOnlyList<StageId> clearedStageIds,
            SkillTreeAssetMapAssembler assetMapAssembler, SkillTreeNodeGraphAssembler nodeGraphAssembler,
            SkillTreeInteractionAssembler interactionAssembler, SkillTreeDialogFlowAssembler dialogFlowAssembler,
            CancellationToken destroyCancellationToken)
        {
            if (uiDocument == null)
            {
                Debug.LogError($"[{nameof(SkillTreeWiringAssembler)}] UIDocument が設定されていません。", _logContext);
                return false;
            }

            if (videoPlayer == null)
            {
                Debug.LogError($"[{nameof(SkillTreeWiringAssembler)}] VideoPlayer が設定されていません。", _logContext);
                return false;
            }

            if (playerData == null)
            {
                Debug.LogError($"[{nameof(SkillTreeWiringAssembler)}] プレイヤー定義アセットが設定されていません。", _logContext);
                return false;
            }

            OutGameUIEvent outGameUIEvent = ServiceLookup.GetOrNull<OutGameUIEvent>();
            if (outGameUIEvent == null)
            {
                Debug.LogError($"[{nameof(SkillTreeWiringAssembler)}] OutGameUIEvent が取得できませんでした。", _logContext);
                return false;
            }

            _skillTreeScreenView = ServiceLookup.GetOrNull<SkillTreeScreenView>();
            if (_skillTreeScreenView == null)
            {
                Debug.LogError($"[{nameof(SkillTreeWiringAssembler)}] SkillTreeScreenView が取得できませんでした。", _logContext);
                return false;
            }

            _rootElement = uiDocument.rootVisualElement;
            // SettingShortcutButton・BackButton・PointsRow・TopBarBackgroundは他のアウトゲーム画面にも
            // 同名で存在し、ドキュメントルートからQ()すると階層順で先に見つかった
            // 別画面の要素を掴んでしまう。研究画面のサブツリーに限定して検索すること。
            VisualElement skillTreeScreenRoot =
                _rootElement.Q<VisualElement>(E_NAME_SKILL_TREE_SCREEN_ROOT);
            _screenScope = skillTreeScreenRoot?.parent;
            if (_screenScope == null)
            {
                Debug.LogError(
                    $"[{nameof(SkillTreeWiringAssembler)}] {E_NAME_SKILL_TREE_SCREEN_ROOT} が見つかりませんでした。",
                    _logContext);
                return false;
            }

            _skillDetailRoot = _screenScope.Q<VisualElement>(E_NAME_SKILL_DETAIL);
            _unlockConfirmBoxRoot = _screenScope.Q<VisualElement>(E_NAME_UNLOCK_CONFIRM_BOX);
            _playerStatusRoot = _screenScope.Q<VisualElement>(E_NAME_PLAYER_STATUS);
            _previewVideoContainerRoot = _screenScope.Q<VisualElement>(E_NAME_PREVIEW_VIDEO_CONTAINER);
            _previewVideoRoot = _screenScope.Q<VisualElement>(E_NAME_PREVIEW_VIDEO);
            _currentPointsLabel = _screenScope.Q<Label>(E_NAME_CURRENT_POINTS_LABEL);
            _topBarBackgroundRoot = _screenScope.Q<VisualElement>(E_NAME_TOP_BAR_BACKGROUND);
            _backButtonRoot = _screenScope.Q<VisualElement>(E_NAME_BACK_BUTTON);
            _settingShortcutButtonRoot = _screenScope.Q<VisualElement>(E_NAME_SETTING_SHORTCUT_BUTTON);
            _pointsRowRoot = _screenScope.Q<VisualElement>(E_NAME_POINTS_ROW);

            if (_skillDetailRoot == null
                || _unlockConfirmBoxRoot == null
                || _playerStatusRoot == null
                || _previewVideoContainerRoot == null
                || _previewVideoRoot == null
                || _currentPointsLabel == null
                || _topBarBackgroundRoot == null
                || _backButtonRoot == null
                || _settingShortcutButtonRoot == null
                || _pointsRowRoot == null)
            {
                Debug.LogError($"[{nameof(SkillTreeWiringAssembler)}] スキルツリー用のUI要素が不足しています。", _logContext);
                return false;
            }

            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.isLooping = true;
            _renderTexture = videoPlayer.targetTexture;
            _previewVideoRoot.style.backgroundImage = Background.FromRenderTexture(_renderTexture);

            _statusBonusEffectIcons = assetMapAssembler.BuildStatusBonusEffectIconMap(statusBonusEffectIconCatalog);
            _skillGenreIcons = assetMapAssembler.BuildSkillGenreIconMap(skillGenreIconCatalog);
            _skillBeatColors = assetMapAssembler.BuildSkillBeatColorMap(skillInputProgressUIConfig);
            nodeGraphAssembler.BuildSkillNodes(
                _rootElement,
                skillNodeBindRepo,
                skillNodeDataRepo,
                skillUnlockData,
                outGameUIEvent,
                skillRepository,
                _statusBonusEffectIcons,
                assetMapAssembler);
            nodeGraphAssembler.BuildNodeConns(_rootElement);
            nodeGraphAssembler.BuildConnBinds(skillNodeBindRepo);
            nodeGraphAssembler.InitializePhaseState(_rootElement, skillNodePhaseBindRepo, skillUnlockData);
            _skillPreviewVideos = assetMapAssembler.BuildVideoClipDict(skillNodeDataRepo);

            _skillDetailScreenView = new SkillDetailScreenView(_skillDetailRoot, outGameUIEvent, comboHexIcon);
            _skillDetailScreenView.HideImmediately();
            _playerStatusScreenView = new PlayerStatusScreenView(
                _playerStatusRoot,
                outGameUIEvent,
                assetMapAssembler.GetStatusIcon(StatusBonusEffectKind.MaxHealth, _statusBonusEffectIcons),
                assetMapAssembler.GetStatusIcon(StatusBonusEffectKind.AttackPower, _statusBonusEffectIcons),
                assetMapAssembler.GetStatusIcon(StatusBonusEffectKind.CriticalChance, _statusBonusEffectIcons),
                assetMapAssembler.GetStatusIcon(StatusBonusEffectKind.CriticalDamage, _statusBonusEffectIcons),
                assetMapAssembler.GetStatusIcon(StatusBonusEffectKind.AreaAttackRange, _statusBonusEffectIcons));
            _previewVideoScreenView = new PreviewVideoScreenView(_previewVideoContainerRoot, outGameUIEvent, videoPlayer, _skillPreviewVideos);
            _previewVideoScreenView.HideImmediately();
            _skillTreeResetDialogView = new SkillTreeResetDialogView(_screenScope, outGameUIEvent);
            _resetButtonRoot = _skillTreeResetDialogView.ResetButtonElement;

            _unlockConfirmDialogView = new UnlockConfirmDialogView(_screenScope, outGameUIEvent);
            _skillTreeViewportView = new SkillTreeViewportView(_screenScope, nodeGraphAssembler.SkillNodeElements);
            // ノード間の移動先と、最初にフォーカスするノードを決める。
            _navigationView = new SkillTreeNavigationView(
                _rootElement,
                nodeGraphAssembler.SkillNodeElements,
                nodeGraphAssembler.CreateNodeConnections(),
                _backButtonRoot,
                _settingShortcutButtonRoot,
                _resetButtonRoot,
                _skillTreeViewportView);
            nodeGraphAssembler.MarkInitialFocusNode(_navigationView);
            _unlockPerformanceView = new SkillTreeUnlockPerformanceView(
                _rootElement,
                _skillTreeViewportView,
                new[]
                {
                    _topBarBackgroundRoot,
                    _backButtonRoot,
                    _settingShortcutButtonRoot,
                    _pointsRowRoot,
                    _currentPointsLabel,
                    _skillDetailRoot,
                    _playerStatusRoot,
                });

            SkillTreeStatusEntity skillTreeEntity = new(
                researchPoint,
                SkillTreeNodeGraphAssembler.CreateSkillNodeIds(skillUnlockData.UnlockedSkillNodeIds),
                SkillTreeNodeGraphAssembler.CreateSkillIds(skillUnlockData.UnlockedSkillIds));
            // 体験版などで解放を禁止するノードがある場合だけ、判定が登録されている。
            Partitura.TryGet(out ISkillNodeLockPolicy skillNodeLockPolicy);
            _skillTreeService = new SkillTreeService(
                nodeGraphAssembler.SkillNodeEntities,
                new ManuscriptSaveDataStore(),
                skillNodeLockPolicy,
                clearedStageIds);
            foreach (KeyValuePair<int, ISkillNodeViewModel> pair in nodeGraphAssembler.SkillNodeViews)
            {
                pair.Value.SetDemoLocked(_skillTreeService.IsPolicyLocked(new SkillNodeId(pair.Key)));
            }
            if (_skillTreeService.AreAllNodesUnlocked())
            {
                nodeGraphAssembler.SetAllNodesUnlockedPhasesVisible();
            }
            skillTreeEntity.SetSkillSlotBonus(
                _skillTreeService.CalculateSkillSlotBonus(skillTreeEntity.UnlockedNodes));
            Partitura.Register(skillTreeEntity, LifetimeEnum.Persistent);
            PlayerStatusBonusCalculator playerStatusBonusCalculator =
                new PlayerStatusBonusCalculator(skillNodeDataRepo.GetAll());

            _skillDetailPresenter = new SkillDetailPresenter(_skillDetailScreenView);
            _skillTreeFocusPresenter = new SkillTreeFocusPresenter(
                _skillTreeService,
                _skillTreeViewportView);
            _playerStatusPresenter = new PlayerStatusPresenter(
                _playerStatusScreenView,
                playerStatusBonusCalculator,
                skillTreeEntity,
                playerData.MaxHealth,
                playerData.BaseDamage,
                playerData.CriticalChance,
                playerData.GetPrimaryCriticalDamageMultiplier(DEFAULT_CRITICAL_DAMAGE_MULTIPLIER),
                playerData.GetPrimaryAttackRange(DEFAULT_AREA_ATTACK_RANGE));
            _playerStatusPresenter.Push();
            UiCommonTextProvider uiTextProvider = new UiCommonTextProvider();
            _skillTreeController = new SkillTreeController(
                _skillDetailScreenView, _skillDetailPresenter, _currentPointsLabel, _skillTreeService,
                _playerStatusPresenter, _previewVideoScreenView, _previewVideoScreenView,
                nodeGraphAssembler.SkillNodeEntities, nodeGraphAssembler.SkillNodeViews,
                nodeGraphAssembler.SkillNodeConnBinds, nodeGraphAssembler.SkillNodeConnViews,
                nodeGraphAssembler.UnlockPhases, nodeGraphAssembler.AllNodesUnlockedPhases,
                _skillPreviewVideos, skillTreeEntity, () => outGameUIEvent.OnOwnedSkillChanged?.Invoke(),
                skillRepository,
                new SkillDisplayTextFormatter(
                    new SkillEffectDescriptionFormatter(uiTextProvider), textProvider: uiTextProvider,
                    masterTextProvider: new MasterTextProvider()),
                _skillGenreIcons, _skillBeatColors, _skillTreeScreenView.SetPoints,
                () => _skillTreeScreenView.ListSeparator);
            _skillTreeScreenView.OnListSeparatorChanged += _skillTreeController.RefreshSelectedText;
            _skillTreeController.OnUnlockSaveFailed += dialogFlowAssembler.HandleUnlockSaveFailed;

            dialogFlowAssembler.Bind(
                _skillTreeController, _unlockConfirmDialogView, _skillTreeResetDialogView,
                _previewVideoScreenView, _skillDetailScreenView, _skillTreeViewportView,
                _unlockPerformanceView, interactionAssembler, destroyCancellationToken);

            interactionAssembler.Bind(
                outGameUIEvent, _skillTreeViewportView, _unlockConfirmDialogView, _skillTreeController,
                _skillDetailScreenView, _skillTreeResetDialogView, _unlockPerformanceView, _navigationView,
                _skillTreeFocusPresenter, skillNodeBindRepo, dialogFlowAssembler,
                _skillDetailRoot, _unlockConfirmBoxRoot);

            _rootElement.RegisterCallback<PointerDownEvent>(interactionAssembler.HandleRootPointerDown, TrickleDown.TrickleDown);
            _rootElement.RegisterCallback<NavigationCancelEvent>(interactionAssembler.HandleRootNavigationCancelHandler, TrickleDown.TrickleDown);
            return true;
        }

        /// <summary>
        ///     ルート要素へ登録したポインタ・キャンセルのコールバックを解除します。
        /// </summary>
        /// <param name="interactionAssembler"> 解除対象のインタラクション組み立てクラスです。 </param>
        public void UnregisterRootCallbacks(SkillTreeInteractionAssembler interactionAssembler)
        {
            if (_rootElement == null)
            {
                return;
            }

            _rootElement.UnregisterCallback<PointerDownEvent>(interactionAssembler.HandleRootPointerDown, TrickleDown.TrickleDown);
            _rootElement.UnregisterCallback<NavigationCancelEvent>(interactionAssembler.HandleRootNavigationCancelHandler, TrickleDown.TrickleDown);
        }

        /// <summary>
        ///     生成したコンポーネントおよびUI参照をすべて解放します。
        /// </summary>
        /// <param name="nodeGraphAssembler"> ノードビュー破棄を委ねるクラスです。 </param>
        /// <param name="interactionAssembler"> 購読解除を委ねるクラスです。 </param>
        /// <param name="dialogFlowAssembler"> 参照解除を委ねるクラスです。 </param>
        public void DisposeComponents(
            SkillTreeNodeGraphAssembler nodeGraphAssembler,
            SkillTreeInteractionAssembler interactionAssembler,
            SkillTreeDialogFlowAssembler dialogFlowAssembler)
        {
            if (_skillTreeScreenView != null && _skillTreeController != null)
            {
                _skillTreeScreenView.OnListSeparatorChanged -= _skillTreeController.RefreshSelectedText;
            }
            if (_skillTreeController != null)
            {
                _skillTreeController.OnUnlockSaveFailed -= dialogFlowAssembler.HandleUnlockSaveFailed;
            }
            interactionAssembler.Unbind();
            dialogFlowAssembler.Unbind();
            _skillTreeScreenView = null;
            _previewVideoScreenView?.Dispose();
            _previewVideoScreenView = null;
            _skillTreeResetDialogView?.Dispose();
            _skillTreeResetDialogView = null;
            _resetButtonRoot = null;
            _screenScope = null;
            _unlockConfirmDialogView?.Dispose();
            _unlockConfirmDialogView = null;
            _skillDetailScreenView?.Dispose();
            _skillDetailScreenView = null;
            _playerStatusScreenView?.Dispose();
            _playerStatusScreenView = null;
            _navigationView?.Dispose();
            _navigationView = null;
            _unlockPerformanceView?.Dispose();
            _unlockPerformanceView = null;
            _skillTreeViewportView?.Dispose();
            _skillTreeViewportView = null;
            _skillTreeController = null;
            _skillTreeService = null;
            _skillDetailPresenter = null;
            _playerStatusPresenter = null;
            _skillTreeFocusPresenter = null;
            nodeGraphAssembler.DisposeNodeViews();
            _rootElement = null;
            _skillDetailRoot = null;
            _unlockConfirmBoxRoot = null;
            _topBarBackgroundRoot = null;
            _backButtonRoot = null;
            _settingShortcutButtonRoot = null;
            _pointsRowRoot = null;
            _playerStatusRoot = null;
            _previewVideoContainerRoot = null;
            _previewVideoRoot = null;
            _currentPointsLabel = null;
            _renderTexture = null;
            _skillPreviewVideos = null;
            _statusBonusEffectIcons = null;
            _skillGenreIcons = null;
            _skillBeatColors = null;
        }
    }
}
