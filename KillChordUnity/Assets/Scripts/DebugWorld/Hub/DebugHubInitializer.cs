using KillChord.DebugWorld.Battle;
using KillChord.DebugWorld.Common;
using KillChord.DebugWorld.Scenario;
using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using KillChord.Runtime.Composition.OutGame.StageSelect;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Experiment;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.Persistent.Experiment;
using KillChord.Runtime.Utility.Identity;
using SymphonyFramework.PartituraModule;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.DebugWorld.Hub
{
    /// <summary>
    ///     裏世界のハブシーンを初期化し、ハブ画面とシーン遷移をつなぐクラスです。
    /// </summary>
    [AddComponentMenu("KillChord/Debug/Hub/DebugHubInitializer")]
    public sealed class DebugHubInitializer : MonoBehaviour
    {
        private const string MISSION_COLLECTION_KEY = "Mission";
        /// <summary> 時計型UIのチュートリアルのミッションIDです。 </summary>
        private const string CLOCK_TUTORIAL_MISSION_ID = "Tutorial_Clock";

        [SerializeField, Tooltip("ハブ画面を表示するUIDocument。")]
        private UIDocument _uiDocument;

        [SerializeField, Tooltip("ステージツリー定義アセットの Addressables キー。")]
        private string _stageTreeAssetKey = "StageTreeAsset";

        [SerializeField, Tooltip("敵Wave定義リポジトリの Addressables キー。")]
        private string _enemyWaveDefinitionRepositoryKey = "EnemyWaveDefinitionRepository";

        [SerializeField, Tooltip("個別の敵定義リポジトリの Addressables キー。")]
        private string _enemyDefinitionRepositoryKey = "EnemyDefinitionRepository";

        [SerializeField, Tooltip("裏世界から再生できるシナリオステージの一覧。")]
        private ScenarioStageAsset[] _scenarioStageAssets;

        private DebugHubView _view;
        private DebugExperimentPanelView _experimentPanelView;
        private readonly GaugeGazeExperimentSettingsStore _experimentSettingsStore = new();
        private DebugBattleCatalog _catalog;
        private DebugScenarioCatalog _scenarioCatalog;
        private bool _isTransitioning;

        private async void Start()
        {
            // ハブに戻ってきたら、前の戦闘・シナリオ設定を外して通常のゲームに戻す。
            DebugBattleSession.End();
            DebugScenarioSession.End();

            bool isSuccess = false;
            try
            {
                await LoadCatalogsAsync(destroyCancellationToken);
                isSuccess = TryCreateView();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
            finally
            {
                CompleteSceneInitialization(isSuccess);
            }
        }

        private void OnDestroy()
        {
            _stageTreeAssetKey.ReleaseLoadedAsset(this);
            _enemyWaveDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            _enemyDefinitionRepositoryKey.ReleaseLoadedAsset(this);

            if (_experimentPanelView != null)
            {
                _experimentPanelView.OnSettingsChanged -= HandleExperimentSettingsChanged;
                _experimentPanelView.Dispose();
                _experimentPanelView = null;
            }

            if (_view == null)
            {
                return;
            }

            _view.OnPlayerControlTestRequested -= HandlePlayerControlTestRequested;
            _view.OnEnemyTestRequested -= HandleEnemyTestRequested;
            _view.OnBossTestRequested -= HandleBossTestRequested;
            _view.OnClockTutorialRequested -= HandleClockTutorialRequested;
            _view.OnScenarioTestRequested -= HandleScenarioTestRequested;
            _view.OnReturnRequested -= HandleReturnRequested;
            _view.Dispose();
            _view = null;
        }

        /// <summary>
        ///     切り替えたゲージ注視の改善案を保存し、次の戦闘から使います。
        /// </summary>
        /// <param name="settings"> 切り替えた後の設定です。 </param>
        private void HandleExperimentSettingsChanged(GaugeGazeExperimentSettings settings)
        {
            _experimentSettingsStore.Save(settings);
        }

        /// <summary>
        ///     敵を出さない戦闘へ出撃します。
        /// </summary>
        private void HandlePlayerControlTestRequested()
        {
            _ = SortieAsync(DebugBattleOverrides.CreatePlayerControlTest());
        }

        /// <summary>
        ///     選んだ敵を出し続ける戦闘へ出撃します。
        /// </summary>
        /// <param name="enemyIndex"> 敵の一覧の位置です。 </param>
        /// <param name="enemyAmount"> 1回に出す数です。 </param>
        private void HandleEnemyTestRequested(int enemyIndex, int enemyAmount)
        {
            if (_catalog == null || !_catalog.TryGetEnemyId(enemyIndex, out EnemyDefinitionId enemyId))
            {
                Debug.LogError($"[{nameof(DebugHubInitializer)}] 選んだ敵が見つかりません。Index: {enemyIndex}", this);
                return;
            }

            _ = SortieAsync(DebugBattleOverrides.CreateEnemyTest(enemyId, enemyAmount));
        }

        /// <summary>
        ///     ボスを1体出す戦闘へ出撃します。
        /// </summary>
        private void HandleBossTestRequested()
        {
            if (_catalog == null || !_catalog.HasBoss)
            {
                Debug.LogError($"[{nameof(DebugHubInitializer)}] ボステストで出すボスが見つかりません。", this);
                return;
            }

            _ = SortieAsync(DebugBattleOverrides.CreateBossTest(_catalog.BossId));
        }

        /// <summary>
        ///     チュートリアルのステージへ出撃し、時計型UIのチュートリアルを遊びます。セーブは止めます。
        /// </summary>
        private void HandleClockTutorialRequested()
        {
            if (_catalog == null || !_catalog.HasTutorialStage)
            {
                Debug.LogError($"[{nameof(DebugHubInitializer)}] チュートリアルのステージが見つかりません。", this);
                return;
            }

            MissionId clockTutorialId = new(DataIDHasher.Compute(MISSION_COLLECTION_KEY, CLOCK_TUTORIAL_MISSION_ID));
            _ = SortieAsync(
                _catalog.TutorialStage,
                () => DebugBattleSession.BeginMission(new DebugMissionOverrides(clockTutorialId)));
        }

        /// <summary>
        ///     選んだストーリーを再生するシナリオシーンへ移ります。
        /// </summary>
        /// <param name="scenarioIndex"> ストーリーの一覧の位置です。 </param>
        private void HandleScenarioTestRequested(int scenarioIndex)
        {
            if (_scenarioCatalog == null
                || !_scenarioCatalog.TryGetScenario(scenarioIndex, out ScenarioStageDefinition scenarioStage))
            {
                Debug.LogError(
                    $"[{nameof(DebugHubInitializer)}] 選んだストーリーが見つかりません。Index: {scenarioIndex}",
                    this);
                return;
            }

            _ = StartScenarioAsync(scenarioStage);
        }

        /// <summary>
        ///     タイトルへ戻るよう求められたら、ハブシーンを閉じてタイトルシーンを開きます。
        /// </summary>
        private async void HandleReturnRequested()
        {
            if (!TryBeginTransition())
            {
                return;
            }

            try
            {
                bool isSuccess = await DebugWorldSceneChanger.ChangeSceneAsync(
                    gameObject.scene.name,
                    DebugWorldSceneNames.TITLE);
                if (!isSuccess)
                {
                    EndTransition();
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                EndTransition();
            }
        }

        /// <summary>
        ///     戦闘設定を登録し、出撃先のステージを選んでインゲームへ移ります。
        ///     <para> 戦闘が終わるとハブシーンへ戻ります。 </para>
        /// </summary>
        /// <param name="overrides"> 登録する戦闘設定です。 </param>
        private Task SortieAsync(DebugBattleOverrides overrides)
        {
            if (_catalog == null || !_catalog.HasBaseStage)
            {
                return Task.CompletedTask;
            }

            return SortieAsync(_catalog.BaseStage, () => DebugBattleSession.Begin(overrides));
        }

        /// <summary>
        ///     戦闘設定を登録し、指定したステージへ出撃します。
        ///     <para> 戦闘が終わるとハブシーンへ戻ります。 </para>
        /// </summary>
        /// <param name="stage"> 出撃先のステージです。 </param>
        /// <param name="beginSession"> 戦闘設定を登録する処理です。 </param>
        private async Task SortieAsync(BattleStageDefinition stage, Action beginSession)
        {
            if (stage == null || !TryBeginTransition())
            {
                return;
            }

            try
            {
                beginSession.Invoke();
                if (!BattleSortieSelectionStateResolver.CreateSelectionService()
                        .TryPrepareBattleSortie(stage, gameObject.scene.name))
                {
                    Debug.LogError(
                        $"[{nameof(DebugHubInitializer)}] 出撃の準備に失敗しました。StageId: {stage.StageId.Value}",
                        this);
                    DebugBattleSession.End();
                    EndTransition();
                    return;
                }

                bool isSuccess = await DebugWorldSceneChanger.ChangeSceneKeepingLoadingAsync(
                    gameObject.scene.name,
                    stage.TargetSceneName);
                if (!isSuccess)
                {
                    DebugBattleSession.End();
                    EndTransition();
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                DebugBattleSession.End();
                EndTransition();
            }
        }

        /// <summary>
        ///     選んだシナリオを登録し、シナリオシーンへ移ります。
        ///     <para> 再生が終わるとハブシーンへ戻ります。 </para>
        /// </summary>
        /// <param name="stage"> 再生するシナリオステージ定義です。 </param>
        private async Task StartScenarioAsync(ScenarioStageDefinition stage)
        {
            if (stage == null || !TryBeginTransition())
            {
                return;
            }

            SelectedScenarioState selectedScenarioState = null;
            try
            {
                if (!Partitura.TryGet(out selectedScenarioState))
                {
                    selectedScenarioState = new SelectedScenarioState();
                    if (!Partitura.Register(selectedScenarioState, LifetimeEnum.Persistent))
                    {
                        Debug.LogError(
                            $"[{nameof(DebugHubInitializer)}] {nameof(SelectedScenarioState)} を登録できませんでした。",
                            this);
                        EndTransition();
                        return;
                    }
                }

                DebugScenarioSession.Begin();
                selectedScenarioState.SelectScenario(stage, gameObject.scene.name);

                string targetSceneName = string.IsNullOrWhiteSpace(stage.TargetSceneName)
                    ? DebugWorldSceneNames.SCENARIO
                    : stage.TargetSceneName;
                // シナリオシーンは自前でロード画面を閉じないため、通常のシーン遷移を使う。
                bool isSuccess = await DebugWorldSceneChanger.ChangeSceneAsync(
                    gameObject.scene.name,
                    targetSceneName);
                if (!isSuccess)
                {
                    selectedScenarioState.Clear();
                    DebugScenarioSession.End();
                    EndTransition();
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                selectedScenarioState?.Clear();
                DebugScenarioSession.End();
                EndTransition();
            }
        }

        /// <summary>
        ///     戦闘テスト用とストーリー再生用のカタログを読み込みます。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        private async Task LoadCatalogsAsync(CancellationToken cancellationToken)
        {
            StageTree stageTree = null;
            try
            {
                StageTreeAsset stageTreeAsset =
                    await _stageTreeAssetKey.LoadAssetAsync<StageTreeAsset>(this, cancellationToken);
                EnemyWaveDefinitionRepository waveDefinitionRepository =
                    await _enemyWaveDefinitionRepositoryKey.LoadAssetAsync<EnemyWaveDefinitionRepository>(
                        this,
                        cancellationToken);
                EnemyDefinitionRepository enemyDefinitionRepository =
                    await _enemyDefinitionRepositoryKey.LoadAssetAsync<EnemyDefinitionRepository>(
                        this,
                        cancellationToken);

                if (stageTreeAsset != null && waveDefinitionRepository != null)
                {
                    stageTree = stageTreeAsset.Create(waveDefinitionRepository);
                }

                if (stageTree == null || enemyDefinitionRepository == null)
                {
                    Debug.LogError($"[{nameof(DebugHubInitializer)}] 戦闘テスト用のデータを読み込めませんでした。", this);
                }
                else
                {
                    _catalog = new DebugBattleCatalog(
                        stageTree,
                        enemyDefinitionRepository,
                        DebugWorldSceneNames.BATTLE);
                    if (!_catalog.HasBaseStage)
                    {
                        Debug.LogError($"[{nameof(DebugHubInitializer)}] 出撃先にできるバトルステージがありません。", this);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                // 戦闘テストを使えなくても、ストーリー再生とタイトルへ戻る操作は使えるようにする。
                Debug.LogException(exception, this);
            }

            _scenarioCatalog = new DebugScenarioCatalog(_scenarioStageAssets, stageTree);
        }

        /// <summary>
        ///     ハブ画面を組み立てます。
        /// </summary>
        /// <returns> 組み立てられた場合はtrueです。 </returns>
        private bool TryCreateView()
        {
            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
            {
                Debug.LogError($"[{nameof(DebugHubInitializer)}] UIDocumentが設定されていません。", this);
                return false;
            }

            bool isBattleAvailable = _catalog != null && _catalog.HasBaseStage;
            bool isBossTestAvailable = _catalog != null && _catalog.HasBoss;
            bool isScenarioAvailable = _scenarioCatalog != null && _scenarioCatalog.HasScenarios;
            _view = new DebugHubView(
                _uiDocument.rootVisualElement,
                _catalog?.EnemyNames,
                isBattleAvailable,
                isBossTestAvailable,
                _catalog != null && _catalog.HasTutorialStage,
                _scenarioCatalog?.ScenarioNames,
                isScenarioAvailable);
            _view.OnPlayerControlTestRequested += HandlePlayerControlTestRequested;
            _view.OnEnemyTestRequested += HandleEnemyTestRequested;
            _view.OnBossTestRequested += HandleBossTestRequested;
            _view.OnScenarioTestRequested += HandleScenarioTestRequested;
            _view.OnClockTutorialRequested += HandleClockTutorialRequested;
            _view.OnReturnRequested += HandleReturnRequested;

            // 試遊で案ごとに比べられるよう、ゲージ注視の改善案の切り替え欄を出す。
            _experimentPanelView = new DebugExperimentPanelView(
                _uiDocument.rootVisualElement,
                _experimentSettingsStore.Load());
            _experimentPanelView.OnSettingsChanged += HandleExperimentSettingsChanged;
            return true;
        }

        /// <summary>
        ///     シーン遷移を始めて、画面の操作を止めます。
        /// </summary>
        /// <returns> 遷移を始められた場合はtrueです。既に遷移中の場合はfalseです。 </returns>
        private bool TryBeginTransition()
        {
            if (_isTransitioning)
            {
                return false;
            }

            _isTransitioning = true;
            _view?.Lock();
            return true;
        }

        /// <summary>
        ///     遷移に失敗したときに、画面の操作を戻します。
        /// </summary>
        private void EndTransition()
        {
            if (this == null)
            {
                return;
            }

            _isTransitioning = false;
            _view?.Unlock();
        }

        /// <summary>
        ///     ロード画面を閉じられるよう、ハブシーンの初期化結果を通知します。
        /// </summary>
        /// <param name="isSuccess"> 初期化に成功した場合はtrueです。 </param>
        private void CompleteSceneInitialization(bool isSuccess)
        {
            if (!Partitura.TryGet(out ISceneInitializationReadiness readiness))
            {
                Debug.LogWarning(
                    $"[{nameof(DebugHubInitializer)}] {nameof(ISceneInitializationReadiness)}が取得できません。"
                    + "常駐シーンを通さずに開いた場合は、タイトルへ戻れません。",
                    this);
                return;
            }

            readiness.Complete(gameObject.scene.name, isSuccess);
        }
    }
}
