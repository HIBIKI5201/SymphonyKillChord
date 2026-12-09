using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Adaptor.OutGame.Sortie;
using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.OutGame.StageSelect;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.Domain.Player;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.InGame.Skill;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.SkillTree;
using KillChord.Runtime.View.OutGame.StageSelect;
using SymphonyFramework.ManuscriptModule;
using SymphonyFramework.PartituraModule;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.StageSelect
{
    /// <summary>
    ///     ステージ選択画面の依存を解決するクラス。
    ///     StageTreeから作戦画面のノードと接続線を生成して各機能を紐付ける。
    /// </summary>
    [AddComponentMenu("KillChord/Composition/StageSelect/StageSelectInitializer")]
    public sealed class StageSelectInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(StageSelectInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 110;

        /// <summary> ステージ詳細画面のルート要素名。 </summary>
        private const string DETAIL_SCREEN_NAME = "StageDetailContainer";
        /// <summary> 設定画面ショートカットボタン要素名。 </summary>
        private const string SETTING_SHORTCUT_BUTTON_NAME = "SettingShortcutButton";
        /// <summary> 装備スキルスロットが空であることを表すID。 </summary>
        private const int EMPTY_SKILL_ID = -1;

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
        private StageProgressService _progressService;
        private StageSelectController _stageSelectController;
        private StageDetailScreenView _detailScreenView;
        private List<StageNodeView> _nodeViews;
        private List<StageNodePresenter> _nodePresenters;
        private Dictionary<StageId, StageNodePresenter> _nodePresenterMap;
        private CancellationTokenSource _cts;
        private bool _isInitialized;
        private bool _isSortieRequesting;
        private OutGameSortieController _outGameSortieController;
        private OutGameMissionSelectController _missionSelectController;
        private string _currentSceneName;
        private StageSelectOpenUseCase _openUseCase;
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
        private SkillInputProgressViewSetting _skillBeatVisualSetting;
        private StageMapView _stageMapView;
        private bool _isSubscribed;
        private VisualElement _rootVisualElement;
        private VisualElement _detailScreenRoot;
        private Button _settingShortcutButton;
        private IDisposable _settingShortcutButtonActivation;
        private StageSelectModuleContainer _moduleContainer;
        private bool _isModuleContainerRegistered;
        private LoadingScreenController _loadingScreenController;
        private bool _isWaitingForLoadingCompleted;
        private bool _isAutomaticTutorialFlowStarted;
        private bool _isForcedSortieMode;
        private StageId _forcedStageId;
        private bool _hasForcedSortiePreparationFailed;
        private StageId _failedForcedSortieStageId;

        /// <summary>
        ///     単体で実行できる初期化を行います。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Init()
        {
            _currentSceneName = gameObject.scene.name;
            return true;
        }

        /// <summary>
        ///     ステージツリー定義をロードします。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async Awaitable<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            // LoadAssetAsyncはキー未設定・ロード失敗のいずれでも例外を投げるため、nullチェックだけでは検出できない。
            try
            {
                _loadedStageTreeAsset =
                    await _stageTreeAssetKey.LoadAssetAsync<StageTreeAsset>(this, cancellationToken);
                _loadedMissionDefinitionRepository =
                    await _missionDefinitionRepositoryKey.LoadAssetAsync<MissionDefinitionRepository>(this, cancellationToken);
                _loadedEnemyWaveDefinitionRepository =
                    await _enemyWaveDefinitionRepositoryKey.LoadAssetAsync<EnemyWaveDefinitionRepository>(this, cancellationToken);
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
                : await Manuscript.LoadAsync<SaveData>();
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
                    await _skillRepositoryKey.LoadAssetAsync<SkillRepository>(this, cancellationToken);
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

        /// <summary>
        ///     システムを構築します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            return Initialize();
        }

        /// <summary>
        ///     他モジュールとの結合を行います。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            Subscribe();
            StartAutomaticTutorialFlowAfterLoading();
            return _isInitialized;
        }

        /// <summary>
        ///     対象ステージを検証し、作戦画面を強制出撃状態で開きます。
        /// </summary>
        /// <param name="stageId"> 強制選択するバトルステージです。 </param>
        /// <returns> 要求を受け付けた場合はtrueです。 </returns>
        private bool TryForceBattleSortie(StageId stageId)
        {
            if (IsSortieBlocked() || !_isSubscribed
                || !Partitura.TryGet(out StageSelectScreenView screenView))
            {
                return false;
            }

            // Demoから毎フレーム要求されても表示アニメーションを再開しない。
            if (_isForcedSortieMode)
            {
                return _forcedStageId.Equals(stageId);
            }

            // 同じ定義不備で準備とログを繰り返さず、新たな解放ステージは再評価する。
            if (_hasForcedSortiePreparationFailed && _failedForcedSortieStageId.Equals(stageId))
            {
                return false;
            }

            if (!_stageTree.TryGetNode(stageId, out StageNode node)
                || node.Definition is not BattleStageDefinition battleStage)
            {
                _hasForcedSortiePreparationFailed = true;
                _failedForcedSortieStageId = stageId;
                Debug.LogError(
                    $"[{nameof(StageSelectInitializer)}] 強制出撃対象のバトルステージ定義がありません。 StageId: {stageId.Value}",
                    this);
                return false;
            }

            if (!TryPrepareBattleSortie(battleStage))
            {
                _hasForcedSortiePreparationFailed = true;
                _failedForcedSortieStageId = stageId;
                Debug.LogError(
                    $"[{nameof(StageSelectInitializer)}] 強制出撃のミッションまたはシーン設定が不正です。 " +
                    $"StageId: {stageId.Value}, MissionId: {battleStage.MissionId.Value}, " +
                    $"BattleSceneName: {battleStage.BattleSceneName}, ReturnSceneName: {_currentSceneName}",
                    this);
                return false;
            }

            _forcedStageId = stageId;
            _isForcedSortieMode = true;
            screenView.SetForcedSortieMode(true);
            _detailScreenView.SetForcedSortieMode(true);
            _detailScreenView.HideImmediately();
            _settingShortcutButton?.SetEnabled(false);
            _stageMapView?.SetInteractable(false);
            _outGameUIEvent.OnShownStageSelectionScreen?.Invoke();
            return true;
        }

        /// <summary>
        ///     ロード済みのAddressablesハンドルを解放します。
        /// </summary>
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

        /// <summary>
        ///     ステージノードが選択されたときのイベントハンドラ。
        ///     クリックと決定操作(コントローラーのAボタン)の両方から通知される。
        ///     クリック時と同じく、選択したノードへフォーカスフレームを固定する。
        /// </summary>
        private void HandleStageNodeSelected(int stageIdValue)
        {
            StageId stageId = new StageId(stageIdValue);
            if (_isForcedSortieMode && !stageId.Equals(_forcedStageId)) { return; }

            _stageMapView?.SelectNode(stageIdValue);

            _stageSelectController.OnStageNodeSelected(stageIdValue);
            ShowStarRowForSelectedNode(stageId);
        }

        /// <summary>
        ///     選択されたノードのサブミッション進捗の星を表示し、それ以外のノードの星は非表示にする。
        /// </summary>
        /// <param name="selectedStageId"> 選択されたステージのID。 </param>
        private void ShowStarRowForSelectedNode(StageId selectedStageId)
        {
            if (_stageMapView == null) { return; }

            bool[] subMissionCleared = _stageTree.TryGetNode(selectedStageId, out StageNode node)
                ? _subMissionAchievementResolver?.Resolve(node)
                : null;
            _stageMapView.ShowStarRow(
                selectedStageId.Value,
                subMissionCleared,
                _achievedStarSprite,
                _unachievedStarSprite);
        }

        /// <summary>
        ///     全ノードのサブミッション進捗の星を非表示にする。
        /// </summary>
        private void HideAllStarRows()
        {
            _stageMapView?.HideAllStarRows();
        }

        /// <summary>
        ///     ステージ詳細画面を閉じるイベントハンドラ。
        /// </summary>
        private void HandleStageDetailClosed()
        {
            if (_isForcedSortieMode) { return; }

            _stageMapView?.ClearSelection(false);
            _detailScreenView.Hide();
            HideAllStarRows();
        }

        /// <summary>
        ///     セーブデータの装備スキルIDから、ステージ詳細パネルのアイコン+発動コマンド表示を組み立てて反映する。
        /// </summary>
        private void UpdateEquippedSkillDisplay()
        {
            IReadOnlyList<int> equipmentSkillIds = _loadedSaveData.SkillBuild.EquipmentSkillIDs;
            var names = new List<string>(equipmentSkillIds.Count);
            var icons = new List<Sprite>(equipmentSkillIds.Count);
            var commandColors = new List<Color[]>(equipmentSkillIds.Count);

            for (int i = 0; i < equipmentSkillIds.Count; i++)
            {
                int skillId = equipmentSkillIds[i];
                string displayName = null;
                Sprite icon = null;
                Color[] steps = null;
                // スキルIDはハッシュ由来で負の値も取り得るため、空スロットの判定は「-1(EMPTY_SKILL_ID)かどうか」で行う。
                if (skillId != EMPTY_SKILL_ID
                    && _loadedSkillRepository != null
                    && _loadedSkillRepository.TryGetSkill(new SkillId(skillId), out SkillTemplate template))
                {
                    displayName = template.DisplayName;
                    icon = template.Icon;
                    steps = BuildSkillCommandColors(template);
                }

                names.Add(displayName);
                icons.Add(icon);
                commandColors.Add(steps);
            }

            _detailScreenView.SetEquippedSkillIcons(names, icons, commandColors, _hexagonSprite);
        }

        /// <summary>
        ///     発動コマンドの配色設定を構築する。失敗しても発動コマンド表示なしで続行する。
        /// </summary>
        /// <returns> 構築した配色設定。未設定または構築失敗時はnull。 </returns>
        private SkillInputProgressViewSetting TryCreateSkillBeatVisualSetting()
        {
            if (_skillBeatVisualConfig == null) { return null; }

            try
            {
                return _skillBeatVisualConfig.Create();
            }
            catch (System.InvalidOperationException exception)
            {
                Debug.LogWarning(
                    $"[{nameof(StageSelectInitializer)}] 発動コマンドの配色設定の構築に失敗しました。"
                        + $" 発動コマンド表示なしで続行します。{exception.Message}",
                    this);
                return null;
            }
        }

        /// <summary>
        ///     スキルの発動コマンド(入力パターン)を、インゲームのスキル入力進行UIと同じ配色へ変換する。
        /// </summary>
        /// <param name="template"> 対象のスキルテンプレート。 </param>
        /// <returns> 発動コマンドの各歩数に対応する色一覧。発動コマンドが無い、または配色設定が未解決の場合はnull。 </returns>
        private Color[] BuildSkillCommandColors(SkillTemplate template)
        {
            if (template.Pattern == null || template.Pattern.Length == 0 || _skillBeatVisualSetting == null)
            {
                return null;
            }

            var colors = new Color[template.Pattern.Length];
            for (int i = 0; i < template.Pattern.Length; i++)
            {
                colors[i] = _skillBeatVisualSetting.GetSetting((int)template.Pattern[i]).NormalColor;
            }

            return colors;
        }

        /// <summary>
        ///     設定画面ショートカットボタンが作動したときの処理。
        /// </summary>
        private void HandleSettingShortcutButtonActivationHandler()
        {
            if (_isForcedSortieMode) { return; }

            _outGameUIEvent.OnShownSettingScreen?.Invoke();
        }

        /// <summary>
        ///     詳細の外側クリックで選択を解除し、別ノードへの選択変更を許可する。
        ///     強制出撃中は外側への入力を遮断する。
        /// </summary>
        /// <param name="evt"> ポインタ押下イベント。 </param>
        private void HandleRootPointerDown(PointerDownEvent evt)
        {
            if (_stageMapView == null || !_stageMapView.IsSelectionLocked) { return; }

            if (evt.target is not VisualElement target) { return; }

            if (_detailScreenRoot != null && _detailScreenRoot.Contains(target)) { return; }

            if (_isForcedSortieMode)
            {
                evt.StopPropagation();
                return;
            }

            if (_stageMapView.IsInsideNode(target)) { return; }

            _outGameUIEvent.OnStageDetailClosed?.Invoke();
        }

        /// <summary>
        ///     ステージ選択画面が閉じられたときのイベントハンドラ。
        /// </summary>
        private void HandleScreenClosed()
        {
            if (_isForcedSortieMode) { return; }

            _stageMapView?.ClearSelection(true);
            _detailScreenView.Hide();
            HideAllStarRows();
        }

        /// <summary>
        ///     ステージクリアを受け取り、後続ノードの解放と接続線アニメーションの完了を待機するイベントハンドラ。
        /// </summary>
        private async void HandleStageCleared(int stageIdValue)
        {
            try
            {
                await CompleteAndAnimateAsync(new StageId(stageIdValue));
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
        ///     出撃ボタンが押されたときの処理。
        ///     ステージタイプに応じてバトル開始またはシナリオ遷移を要求します。
        /// </summary>
        private async void HandleSortieRequested()
        {
            if (IsSortieBlocked()) { return; }
            _isSortieRequesting = true;
            try
            {
                if (!_stageSelectController.TryGetSortieInfo(out StageDefinition stageDefinition))
                {
                    return;
                }

                // 表示切替中に残っている以前の選択からは出撃させない。
                if (_isForcedSortieMode && !stageDefinition.StageId.Equals(_forcedStageId))
                {
                    return;
                }

                ReserveNodeTransitionChain(stageDefinition);
                if (stageDefinition is BattleStageDefinition battleStageDefinition)
                {
                    _selectedScenarioState.Clear();
                    if (!TryPrepareBattleSortie(battleStageDefinition))
                    {
                        _pendingNodeTransitionState?.Clear();
                        return;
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
                    _detailScreenView.HideImmediately();
                }

                bool requested;
                try
                {
                    requested = await _outGameSortieController.RequestSortieAsync(
                        stageDefinition.StageType,
                        _currentSceneName,
                        stageDefinition.TargetSceneName,
                        _cts.Token);
                }
                catch (OperationCanceledException)
                {
                    // シーン終了・キャンセル時は詳細画面を復元しません。
                    throw;
                }
                catch
                {
                    if (isScenarioStage && this != null)
                    {
                        _ = _detailScreenView.Show();
                    }

                    throw;
                }

                if (!requested)
                {
                    if (isScenarioStage && this != null)
                    {
                        _ = _detailScreenView.Show();
                    }

                    _pendingNodeTransitionState?.Clear();
                    return;
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                _isSortieRequesting = false;
            }
        }

        /// <summary>
        ///     バトルステージとミッションの選択状態を構築します。
        /// </summary>
        /// <param name="stageDefinition"> 出撃するステージ定義です。 </param>
        /// <returns> 出撃準備に成功した場合はtrueです。 </returns>
        private bool TryPrepareBattleSortie(BattleStageDefinition stageDefinition)
        {
            if (_battleSortieSelectionService == null)
            {
                return false;
            }

            return _battleSortieSelectionService.TryPrepareBattleSortie(stageDefinition, _currentSceneName);
        }

        /// <summary>
        ///     作戦画面が表示された時の処理。
        ///     セーブデータ等から新たにクリアされたステージを検出し、後続ノードの解放アニメーションを再生します。
        /// </summary>
        private async void HandleStageSelectScreenCompleted()
        {
            try
            {
                VisualElement initialFocusBefore = _stageMapView?.InitialFocusElement;
                Partitura.TryGet(out StageSelectScreenView screenView);
                VisualElement focusedBefore = screenView?.FocusedElement;

                // 改造画面での編成変更が反映されるよう、表示のたびに装備スキルアイコンを最新化する。
                UpdateEquippedSkillDisplay();
                if (_isForcedSortieMode)
                {
                    // 作戦画面のフェードとフォーカス復元が済んでから詳細を開く。
                    HandleStageNodeSelected(_forcedStageId.Value);
                }

                await ApplyNewlyClearedStagesAsync(_cts.Token);

                // 解放演出中に移動・決定したフォーカスや、他画面からの復元は上書きしない。
                VisualElement initialFocusAfter = _stageMapView?.InitialFocusElement;
                bool isSelectionLocked = _stageMapView?.IsSelectionLocked ?? false;
                if (_isInitialized && !_isForcedSortieMode && !isSelectionLocked
                    && screenView != null && initialFocusAfter != initialFocusBefore
                    && (focusedBefore == null || focusedBefore == initialFocusBefore)
                    && (screenView.FocusedElement == focusedBefore
                        || screenView.FocusedElement == initialFocusBefore))
                {
                    screenView.RestoreFocus();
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

        /// <summary>
        ///     システムを構築します。
        /// </summary>
        private bool Initialize()
        {
            if (!Partitura.TryGet(out _selectedBattleStageState))
            {
                _selectedBattleStageState = new SelectedBattleStageState();

                Partitura.Register(_selectedBattleStageState, LifetimeEnum.Persistent);
            }

            if (!Partitura.TryGet(out _selectedMissionState))
            {
                _selectedMissionState = new SelectedMissionState();

                Partitura.Register(_selectedMissionState, LifetimeEnum.Persistent);
            }

            if (!Partitura.TryGet(out _pendingNodeTransitionState))
            {
                _pendingNodeTransitionState = new PendingNodeTransitionState();
                Partitura.Register(_pendingNodeTransitionState, LifetimeEnum.Persistent);
            }

            _battleSortieSelectionService = BattleSortieSelectionStateResolver.CreateSelectionService();
            _missionSelectController = new OutGameMissionSelectController(_selectedMissionState);

            if (!Partitura.TryGet(out _outGameUIEvent))
            {
#if UNITY_EDITOR
                Debug.LogError($"[{nameof(StageSelectInitializer)}] OutGameUIEvent が取得できませんでした。", this);
#endif
                return false;
            }

            if (!Partitura.TryGet(out _outGameSortieController))
            {
#if UNITY_EDITOR
                Debug.LogError($"[{nameof(StageSelectInitializer)}] OutGameSortieController が取得できませんでした。", this);
#endif
                return false;
            }

            if (!Partitura.TryGet(out _selectedScenarioState))
            {
#if UNITY_EDITOR
                Debug.LogError($"[{nameof(StageSelectInitializer)}] SelectedScenarioState が取得できませんでした。", this);
#endif
                return false;
            }

            if (_uiDocument == null)
            {
#if UNITY_EDITOR
                Debug.LogError($"[{nameof(StageSelectInitializer)}] UIDocument が設定されていません。", this);
#endif
                return false;
            }

            if (_loadedStageTreeAsset == null)
            {
#if UNITY_EDITOR
                Debug.LogError($"[{nameof(StageSelectInitializer)}] StageTreeAsset が設定されていません。", this);
#endif
                return false;
            }

            VisualElement root = _uiDocument.rootVisualElement;

            // 詳細画面のルート要素を取得する
            VisualElement detailRoot = root.Q<VisualElement>(DETAIL_SCREEN_NAME);
            if (detailRoot == null)
            {
#if UNITY_EDITOR
                Debug.LogError($"[{nameof(StageSelectInitializer)}] {DETAIL_SCREEN_NAME} が見つかりませんでした。", this);
#endif
                return false;
            }

            // --- Domain 層 ---
            _stageTree = _loadedStageTreeAsset.Create(_loadedEnemyWaveDefinitionRepository);

            // --- Application 層 ---
            _progressService = new StageProgressService(_stageTree);

            // セーブデータ連携
            IStageClearRepository clearRepository =
                new SaveDataClearStageRepository(_loadedSaveData.StageProgress);
            _openUseCase = new StageSelectOpenUseCase(_stageTree, _progressService, clearRepository);

            // Presenter 生成前に既知のクリアステージをツリーへ反映する。
            _openUseCase.ApplySavedClearedStages();
            // --- View 層（詳細画面） ---
            _detailScreenView = new StageDetailScreenView(detailRoot, _outGameUIEvent);
            _detailScreenView.HideImmediately();
            _skillBeatVisualSetting = TryCreateSkillBeatVisualSetting();
            UpdateEquippedSkillDisplay();

            _rootVisualElement = root;
            _detailScreenRoot = detailRoot;
            _rootVisualElement.RegisterCallback<PointerDownEvent>(
                HandleRootPointerDown, TrickleDown.TrickleDown);

            _settingShortcutButton = root.Q<Button>(SETTING_SHORTCUT_BUTTON_NAME);
            if (_settingShortcutButton != null)
            {
                _settingShortcutButton.MakeNavigable();
                // Button.clicked/ClickEventはコントローラーの決定操作(NavigationSubmitEvent)には反応しないため、
                // MakeNavigable() とあわせて RegisterActivation() でクリックと決定操作を1つの処理へ統合する。
                _settingShortcutButtonActivation =
                    _settingShortcutButton.RegisterActivation(HandleSettingShortcutButtonActivationHandler);
            }

            // --- View 層（接続線・ノード）---
            var layoutBuilder = new StageMapLayoutBuilder();
            IReadOnlyDictionary<StageId, StageMapNodePosition> nodePositions;
            try
            {
                nodePositions = layoutBuilder.Build(_stageTree, out int rootCount);
#if UNITY_EDITOR
                if (rootCount > 1)
                {
                    Debug.LogWarning(
                        $"[{nameof(StageSelectInitializer)}] 起点ステージが{rootCount}個あります。" +
                        "作戦画面の左端に複数配置します。",
                        this);
                }
#endif
            }
            catch (System.InvalidOperationException exception)
            {
                Debug.LogError($"[{nameof(StageSelectInitializer)}] {exception.Message}", this);
                return false;
            }

            _stageMapView?.Dispose();
            _stageMapView = new StageMapView(root, _unachievedStarSprite);
            if (!_stageMapView.TryBuild(
                    CreateNodeDisplays(nodePositions),
                    CreateConnectionDisplays()))
            {
                return false;
            }

            BuildNodeComponents();

            // --- Adaptor 層 ---
            BuildControllers();

            _moduleContainer = new StageSelectModuleContainer(
                _stageTree,
                _battleSortieSelectionService,
                _currentSceneName,
                TryForceBattleSortie);
            _isModuleContainerRegistered = Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
            if (!_isModuleContainerRegistered)
            {
                Debug.LogError(
                    $"[{nameof(StageSelectInitializer)}] {nameof(StageSelectModuleContainer)} を登録できませんでした。",
                    this);
                return false;
            }

            _cts = new CancellationTokenSource();
            _isInitialized = true;
            return true;
        }

        /// <summary>
        ///     登録済みサービスやイベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            // 購読を解除し、自身が登録したコンテナだけを解除する。
            UnsubscribeLoadingCompleted();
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
            _isForcedSortieMode = false;
            _forcedStageId = default;
            _hasForcedSortiePreparationFailed = false;
            _failedForcedSortieStageId = default;
            // 操作の登録と、背景・マップの設定を解除する。
            if (_rootVisualElement != null)
            {
                _rootVisualElement.UnregisterCallback<PointerDownEvent>(
                    HandleRootPointerDown, TrickleDown.TrickleDown);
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
            DisposeNodeComponents();
            _cts?.Dispose();
            _cts = null;
            ReleaseLoadedResources();
            _battleSortieSelectionService = null;
            _loadingScreenController = null;
            _isAutomaticTutorialFlowStarted = false;
            _subMissionAchievementResolver = null;
            _skillBeatVisualSetting = null;
            _isInitialized = false;
        }

        /// <summary>
        ///     OutGameを開いたロードが完了してからチュートリアルの自動遷移を開始します。
        /// </summary>
        private void StartAutomaticTutorialFlowAfterLoading()
        {
            if (!Partitura.TryGet(out _loadingScreenController)
                || !_loadingScreenController.IsLoading)
            {
                ExecuteAutomaticTutorialFlow();
                return;
            }

            _loadingScreenController.LoadingCompleted += HandleLoadingCompleted;
            _isWaitingForLoadingCompleted = true;

            // 状態確認とイベント購読の間にロードが完了した場合にも開始を取りこぼさない。
            if (!_loadingScreenController.IsLoading)
            {
                UnsubscribeLoadingCompleted();
                ExecuteAutomaticTutorialFlow();
            }
        }

        /// <summary>
        ///     OutGameを開いたロードの完了通知を受け取ります。
        /// </summary>
        /// <param name="isSuccess"> ロードに成功した場合はtrueです。 </param>
        private void HandleLoadingCompleted(bool isSuccess)
        {
            UnsubscribeLoadingCompleted();
            if (isSuccess)
            {
                ExecuteAutomaticTutorialFlow();
            }
        }

        /// <summary>
        ///     ロード完了イベントの購読を解除します。
        /// </summary>
        private void UnsubscribeLoadingCompleted()
        {
            if (!_isWaitingForLoadingCompleted || _loadingScreenController == null)
            {
                return;
            }

            _loadingScreenController.LoadingCompleted -= HandleLoadingCompleted;
            _isWaitingForLoadingCompleted = false;
        }

        /// <summary>
        ///     保存状態に応じたチュートリアルの自動処理を一つずつ実行します。
        /// </summary>
        private async void ExecuteAutomaticTutorialFlow()
        {
            if (_isAutomaticTutorialFlowStarted)
            {
                return;
            }

            _isAutomaticTutorialFlowStarted = true;
            try
            {
                // LoadingCompletedの他の購読者が旧セッションの後処理を終えてから次のロードを開始する。
                await Awaitable.NextFrameAsync(_cts.Token);
                if (!_isInitialized)
                {
                    return;
                }

                // Title開始処理はOutGameロード完了後にTitleアンロードを続けて実行する。
                // 次のセッションが始まっていた場合は、その完了も待ってから自動遷移する。
                if (_loadingScreenController != null
                    && _loadingScreenController.IsLoading)
                {
                    _isAutomaticTutorialFlowStarted = false;
                    StartAutomaticTutorialFlowAfterLoading();
                    return;
                }

                if (await TryExecutePendingNodeTransitionAfterReturnAsync())
                {
                    return;
                }

                if (TryStartTutorialSegment())
                {
                    return;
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

        /// <summary>
        ///     UIイベントを購読します。
        /// </summary>
        private void Subscribe()
        {
            if (!_isInitialized || _outGameUIEvent == null || _isSubscribed) { return; }
            _outGameUIEvent.OnStageNodeSelected += HandleStageNodeSelected;
            _outGameUIEvent.OnStageDetailClosed += HandleStageDetailClosed;
            _outGameUIEvent.OnScreenClosed += HandleScreenClosed;
            _outGameUIEvent.OnStageCleared += HandleStageCleared;
            _outGameUIEvent.OnSortieRequested += HandleSortieRequested;
            _outGameUIEvent.OnStageSelectScreenCompleted += HandleStageSelectScreenCompleted;
            _isSubscribed = true;
        }

        /// <summary>
        ///     UIイベントの購読を解除します。
        /// </summary>
        private void Unsubscribe()
        {
            if (!_isInitialized || _outGameUIEvent == null || !_isSubscribed) { return; }
            _outGameUIEvent.OnStageNodeSelected -= HandleStageNodeSelected;
            _outGameUIEvent.OnStageDetailClosed -= HandleStageDetailClosed;
            _outGameUIEvent.OnScreenClosed -= HandleScreenClosed;
            _outGameUIEvent.OnStageCleared -= HandleStageCleared;
            _outGameUIEvent.OnSortieRequested -= HandleSortieRequested;
            _outGameUIEvent.OnStageSelectScreenCompleted -= HandleStageSelectScreenCompleted;
            _isSubscribed = false;
        }

        /// <summary>
        ///     StageNodeViewとStageNodePresenterを生成して各リストへ登録する。
        /// </summary>
        private void BuildNodeComponents()
        {
            _nodeViews = new List<StageNodeView>(_stageTree.Nodes.Count);
            _nodePresenters = new List<StageNodePresenter>(_stageTree.Nodes.Count);
            _nodePresenterMap = new Dictionary<StageId, StageNodePresenter>(_stageTree.Nodes.Count);

            // ノードのアニメーションを順番に再生するためのシーケンサーを生成する
            var sequencer = new StageNodeAnimationSequencer();

            for (int i = 0; i < _stageTree.Nodes.Count; i++)
            {
                StageNode node = _stageTree.Nodes[i];
                StageId stageId = node.Id;
                VisualElement nodeElement = _stageMapView.NodeElements[stageId.Value];
                var nodeView = new StageNodeView(nodeElement, stageId.Value, _outGameUIEvent);

                // このノードへの接続線View一覧を取得する（存在しない場合はnull）。
                IReadOnlyList<IStageConnectionViewModel> incomingConnectionViews =
                    _stageMapView.GetIncomingConnections(stageId.Value);

                var nodePresenter = new StageNodePresenter(
                    node,
                    nodeView,
                    incomingConnectionViews,
                    sequencer);

                _nodeViews.Add(nodeView);
                _nodePresenters.Add(nodePresenter);
                // ID で引けるようにマップへも登録する
                _nodePresenterMap.Add(stageId, nodePresenter);
            }

            UpdateInitialStageFocus();
        }

        /// <summary>
        ///     接続関係から配置した進行列が最も先の、解放済みノードを初期フォーカスにします。
        ///     同じ列では既存のノード順を維持し、クリア済みの最終ステージも候補に含めます。
        /// </summary>
        private void UpdateInitialStageFocus()
        {
            // 解放演出の待機中にシーンが破棄された場合は、解放済みUIへ触らない。
            if (_stageMapView == null || _stageTree == null)
            {
                return;
            }

            List<int> unlockedStageIds = new(_stageTree.Nodes.Count);
            foreach (StageNode node in _stageTree.Nodes)
            {
                if (node.Status != StageStatus.Locked)
                {
                    unlockedStageIds.Add(node.Id.Value);
                }
            }

            _stageMapView.UpdateInitialFocus(unlockedStageIds);
        }

        /// <summary>
        ///     ステージツリーの配置から、作戦マップに置くノードの表示情報を作ります。
        /// </summary>
        /// <param name="nodePositions"> ステージID別のグリッド位置。</param>
        /// <returns> ノード順の表示情報。</returns>
        private List<StageMapNodeDisplay> CreateNodeDisplays(
            IReadOnlyDictionary<StageId, StageMapNodePosition> nodePositions)
        {
            List<StageMapNodeDisplay> nodes = new(_stageTree.Nodes.Count);
            for (int i = 0; i < _stageTree.Nodes.Count; i++)
            {
                StageNode node = _stageTree.Nodes[i];
                StageMapNodePosition position = nodePositions[node.Id];
                nodes.Add(new StageMapNodeDisplay(
                    node.Id.Value,
                    position.Column,
                    position.Row,
                    node.Definition.StageType == StageType.Battle,
                    node.Definition.StageName));
            }

            return nodes;
        }

        /// <summary>
        ///     ステージツリーの接続から、作戦マップに引く接続線の表示情報を作ります。
        /// </summary>
        /// <returns> 接続線の表示情報。</returns>
        private List<StageMapConnectionDisplay> CreateConnectionDisplays()
        {
            List<StageMapConnectionDisplay> connections = new(_stageTree.Connections.Count);
            for (int i = 0; i < _stageTree.Connections.Count; i++)
            {
                StageNodeConnection connection = _stageTree.Connections[i];
                connections.Add(new StageMapConnectionDisplay(
                    connection.FromStageId.Value,
                    connection.ToStageId.Value));
            }

            return connections;
        }

        /// <summary>
        ///     Adaptor 層のコントローラーを構築します。
        /// </summary>
        private void BuildControllers()
        {
            _subMissionAchievementResolver = new SubMissionAchievementResolver(
                _loadedMissionDefinitionRepository,
                _loadedSaveData.StageProgress);
            var detailPresenter = new StageDetailPresenter(
                _detailScreenView,
                _loadedMissionDefinitionRepository,
                _subMissionAchievementResolver,
                _loadedSaveData);
            _stageSelectController = new StageSelectController(_stageTree, detailPresenter, _detailScreenView);
        }

        /// <summary>
        ///     共有選択・予約を変更する前に、進行中の出撃やロードを確認します。
        /// </summary>
        private bool IsSortieBlocked()
        {
            if (!_isInitialized || _isSortieRequesting) { return true; }
            if (Partitura.TryGet(out SceneTransitionController transition)
                && (transition.HasScenarioBattleSortie || transition.PersistentLifetimeToken.IsCancellationRequested))
            {
                return true;
            }
            return _loadingScreenController != null && _loadingScreenController.IsLoading;
        }

        /// <summary>
        ///     現在のステージから連続する自動遷移を予約します。
        /// </summary>
        /// <param name="stageDefinition"> 出撃対象のステージ定義です。 </param>
        private void ReserveNodeTransitionChain(StageDefinition stageDefinition)
        {
            // 予約を消してから、自動遷移の連鎖を先頭から順に予約する。
            if (_pendingNodeTransitionState == null)
            {
                return;
            }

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
                // 同じステージに戻ってきた場合は循環しているため、予約を消して中止する。
                if (!visitedStageIds.Add(currentStageDefinition.StageId))
                {
#if UNITY_EDITOR
                    Debug.LogError(
                        $"[{nameof(StageSelectInitializer)}] 自動遷移に循環があります。" +
                        $"StageId: {currentStageDefinition.StageId.Value}",
                        this);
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
        ///     バトルからホームへ戻った後の予約済み自動遷移を実行する。
        /// </summary>
        private async Task<bool> TryExecutePendingNodeTransitionAfterReturnAsync()
        {
            if (IsSortieBlocked()) { return true; }
            _isSortieRequesting = true;
            try
            {
                if (_pendingNodeTransitionState == null
                    || !_pendingNodeTransitionState.HasPending)
                {
                    return false;
                }

                if (!_pendingNodeTransitionState.TryConsumeCompleted(
                        out PendingNodeTransition pendingNodeTransition))
                {
                    _pendingNodeTransitionState.Clear();
                    return true;
                }

                if (!await ExecutePendingNodeTransitionAsync(pendingNodeTransition))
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
        private bool TryStartTutorialSegment()
        {
            if (IsSortieBlocked()) { return true; }

            if (!_isInitialized
                || _loadedSaveData == null
                || _pendingNodeTransitionState.HasPending)
            {
                return false;
            }

            switch (_loadedSaveData.Tutorial.Phase)
            {
                case TutorialPhase.OpeningScenarioCompleted:
                    if (!_stageTree.TryGetTutorialNode(out StageNode tutorialNode)
                        || tutorialNode.Definition is not BattleStageDefinition tutorialBattle
                        || !TryPrepareBattleSortie(tutorialBattle))
                    {
                        Debug.LogError(
                            $"[{nameof(StageSelectInitializer)}] チュートリアル戦闘を準備できませんでした。",
                            this);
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
        ///     予約済み遷移の対象ステージを自動開始する。
        /// </summary>
        /// <param name="pendingNodeTransition"> 実行する予約済み遷移。</param>
        /// <returns> 開始要求に成功した場合はtrue。</returns>
        private async Task<bool> ExecutePendingNodeTransitionAsync(
            PendingNodeTransition pendingNodeTransition)
        {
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
                    _cts.Token);
            }

            return false;
        }

        /// <summary>
        ///     ステージの進行を完了として記録し、後続ノードの接続線アニメーションが完了するまで待機します。
        /// </summary>
        /// <param name="clearedId"> クリアしたステージの ID。</param>
        private async Task CompleteAndAnimateAsync(StageId clearedId)
        {
            _progressService.CompleteStage(clearedId);
            var nextIds = _stageTree.GetNextIds(clearedId);
            for (var i = 0; i < nextIds.Count; i++)
            {
                if (!_nodePresenterMap.TryGetValue(nextIds[i], out var presenter)) { continue; }
                await presenter.TransitionTask;
            }

            UpdateInitialStageFocus();
        }

        /// <summary>
        ///     ノードビューとノードプレゼンターのリソースを解放します。
        /// </summary>
        private void DisposeNodeComponents()
        {
            if (_nodeViews != null)
            {
                for (var i = 0; i < _nodeViews.Count; i++)
                {
                    _nodeViews[i].Dispose();
                }
                _nodeViews.Clear();
            }

            if (_nodePresenters != null)
            {
                for (var i = 0; i < _nodePresenters.Count; i++)
                {
                    _nodePresenters[i].Dispose();
                }
                _nodePresenters.Clear();
                _nodePresenterMap.Clear();
            }
        }

        /// <summary>
        ///     新規クリア済みステージを検出し、後続ノードの解放アニメーションを再生します。
        ///     新規クリアがなければ何も行いません。
        /// </summary>
        private async Task ApplyNewlyClearedStagesAsync(CancellationToken token)
        {
            var newlyClearedIds = _openUseCase.GetNewlyClearedIds();

            for (var i = 0; i < newlyClearedIds.Count; i++)
            {
                if (token.IsCancellationRequested) { return; }
                await CompleteAndAnimateAsync(newlyClearedIds[i]);
            }
        }

    }
}
