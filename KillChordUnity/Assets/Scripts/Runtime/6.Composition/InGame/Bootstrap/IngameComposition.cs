using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.Persistent.Load;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.Utility.Collections;
using KillChord.Runtime.Utility.Constant;
using KillChord.Runtime.Utility.Diagnostics;
using KillChord.Runtime.View.InGame.Camera;
using SymphonyFramework.AttaccaModule;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KillChord.Runtime.Composition.InGame.Bootstrap
{
    /// <summary>
    ///     インゲーム初期化ライフサイクルを実行するクラスです。
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrderConst.INITIALIZATION)]
    [AddComponentMenu("KillChord/Composition/Bootstrap/IngameComposition")]
    public sealed class IngameComposition : MonoBehaviour
    {
        /// <summary>
        ///     シーンロードと初期化フェーズを開始します。
        /// </summary>
        private void Start()
        {
            string sceneName = gameObject.scene.name;
            Partitura.TryGet(out SceneTransitionController transition);
            bool isDedicated = transition != null
                && transition.TryGetScenarioBattleInitialization(sceneName, out _);
            CancellationToken initializationToken = destroyCancellationToken;
            if (isDedicated)
            {
                transition.TryGetScenarioBattleInitialization(sceneName, out initializationToken);
            }

            Task initialization = InitializeAsync(sceneName, transition, isDedicated, initializationToken);
            if (isDedicated)
            {
                transition.RegisterScenarioBattleInitialization(sceneName, initialization);
            }
        }

        /// <summary>
        ///     手動復帰前に初期化の終了を確認できるよう、Task を公開します。
        /// </summary>
        private async Task InitializeAsync(string sceneName, SceneTransitionController transition,
            bool isDedicated, CancellationToken initializationToken)
        {
            if (!PersistentBootState.IsBootedThroughPersistentFlow)
            {
                DevLog.Log(
                    $"[{nameof(IngameComposition)}] " +
                    $"常駐シーンが未起動のため、インゲーム初期化を行いません。{gameObject.scene.name}");
                return;
            }

            bool isSuccess = false;

            try
            {
                RegisterCurrentScenePriority();

                initializationToken.ThrowIfCancellationRequested();

                if (!TryResolveBootDependencies(
                    out SelectedBattleStageState selectedBattleStageState,
                    out ILoadingOperationExecutor operationExecutor,
                    out ISceneTransitionService sceneTransitionService))
                {
                    FailActiveLoadingSession();
                    return;
                }

                if (!selectedBattleStageState.HasSelectedBattleStage)
                {
                    Debug.LogError($"[{nameof(IngameComposition)}] バトルステージが選択されていません。", this);
                    FailActiveLoadingSession();
                    return;
                }

                LoadingExecutionOptions options = LoadingExecutionOptions.ContinueAndComplete(
                    LoadingConstants.IN_GAME_SCENE_LOAD_END_PROGRESS,
                    1f);

                isSuccess = await operationExecutor.ExecuteAsync(
                    async totalProgress =>
                    {
                        LoadingProgressRange stageLoadProgress = new(
                            totalProgress,
                            0f,
                            LoadingConstants.STAGE_LOAD_END_PROGRESS);

                        bool loadSuccess = await sceneTransitionService.LoadAdditiveAsync(
                            selectedBattleStageState.BattleSceneName,
                            stageLoadProgress,
                            isDedicated ? transition.PersistentLifetimeToken : initializationToken);
                        // 開始済みUnityロードの終了後に停止を確認し、後続フェーズを開始しません。
                        initializationToken.ThrowIfCancellationRequested();
                        if (!loadSuccess)
                        {
                            Debug.LogError($"[{nameof(IngameComposition)}] バトルシーンの読み込みに失敗しました。", this);
                            return false;
                        }

                        if (!await WaitForStageSceneReadyAsync(
                                selectedBattleStageState.BattleSceneName,
                                initializationToken))
                        {
                            Debug.LogError($"[{nameof(IngameComposition)}] バトルシーンの初期化待機に失敗しました。", this);
                            return false;
                        }

                        _modules = CollectModules();
                        if (_modules.Count == 0)
                        {
                            Debug.LogWarning($"[{nameof(IngameComposition)}] 初期化モジュールが見つかりません。", this);
                            return true;
                        }

                        // 本番の既定値か裏世界の差し替えかを、ここで一度だけ決めて全モジュールへ渡す。
                        ApplyPlayConfiguration(_modules, InGamePlayConfiguration.ResolveCurrent());

                        LoadingProgressRange initializeProgress = new(
                            totalProgress,
                            LoadingConstants.STAGE_LOAD_END_PROGRESS,
                            1f);

                        return await _initializationCoordinator.InitializeAsync(
                            _modules,
                            initializeProgress,
                            initializationToken);
                    },
                    options,
                    initializationToken);

                if (!isSuccess)
                {
                    FailActiveLoadingSession();
                    return;
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                FailActiveLoadingSession();
                Debug.LogException(exception, this);
            }
            finally
            {
                if (isDedicated && initializationToken.IsCancellationRequested)
                {
                    isSuccess = false;
                    FailActiveLoadingSession();
                }
                if (Partitura.TryGet<ISceneInitializationReadiness>(out var readiness))
                {
                    readiness.Complete(sceneName, isSuccess);
                }
            }
        }

        /// <summary>
        ///     現在のインゲームシーン優先度を登録します。
        /// </summary>
        private void RegisterCurrentScenePriority()
        {
            bool isRegistered = Attacca.RegisterLoadedScene(
                gameObject.scene.name,
                ScenePriorityResolver.Resolve(gameObject.scene.name));
            if (!isRegistered)
            {
                Debug.LogWarning($"[{nameof(IngameComposition)}] シーン優先度登録に失敗しました。{gameObject.scene.name}", this);
            }
        }

        /// <summary>
        ///     登録順の逆順でモジュールを終了します。
        /// </summary>
        private void OnDestroy()
        {
            InitializationModuleShutdown.ShutdownAll(_modules, nameof(IngameComposition), this);
            _modules = null;
        }

        /// <summary>
        ///     シーン内の初期化モジュールを収集して実行順に並べます。
        /// </summary>
        /// <returns> 実行対象モジュール一覧です。 </returns>
        private List<IInGameInitializationModule> CollectModules()
        {
            return FindObjectsByType<InGameInitializationModuleBase>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(module => module.isActiveAndEnabled || (module.IncludeWhenInactive && module.enabled))
                .Cast<IInGameInitializationModule>()
                .OrderBy(module => module.Order)
                .ToList();
        }

        /// <summary>
        ///     今回のプレイ構成を全モジュールへ渡します。
        /// </summary>
        /// <param name="modules"> 実行対象モジュール一覧です。 </param>
        /// <param name="playConfiguration"> 今回のプレイ構成です。 </param>
        private static void ApplyPlayConfiguration(
            IReadOnlyList<IInGameInitializationModule> modules,
            InGamePlayConfiguration playConfiguration)
        {
            foreach (IInGameInitializationModule module in modules)
            {
                module.ApplyPlayConfiguration(playConfiguration);
            }
        }

        /// <summary>
        ///     起動に必要な常駐サービスを解決します。
        /// </summary>
        /// <param name="selectedBattleStageState"> 選択中ステージ状態です。 </param>
        /// <param name="operationExecutor"> ロード実行器です。 </param>
        /// <param name="sceneTransitionService"> シーン遷移サービスです。 </param>
        /// <returns> 解決に成功した場合はtrue。 </returns>
        private bool TryResolveBootDependencies(
            out SelectedBattleStageState selectedBattleStageState,
            out ILoadingOperationExecutor operationExecutor,
            out ISceneTransitionService sceneTransitionService)
        {
            operationExecutor = null;
            sceneTransitionService = null;

            selectedBattleStageState = ServiceLookup.GetOrNull<SelectedBattleStageState>();
            if (selectedBattleStageState == null)
            {
                Debug.LogError($"[{nameof(IngameComposition)}] {nameof(SelectedBattleStageState)} が取得できませんでした。", this);
                return false;
            }

            operationExecutor = ServiceLookup.GetOrNull<ILoadingOperationExecutor>();
            if (operationExecutor == null)
            {
                Debug.LogError($"[{nameof(IngameComposition)}] {nameof(ILoadingOperationExecutor)} が取得できませんでした。", this);
                return false;
            }

            sceneTransitionService = ServiceLookup.GetOrNull<ISceneTransitionService>();
            if (sceneTransitionService == null)
            {
                Debug.LogError($"[{nameof(IngameComposition)}] {nameof(ISceneTransitionService)} が取得できませんでした。", this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     実行中のロードセッションを失敗として終了します。
        /// </summary>
        private void FailActiveLoadingSession()
        {
            if (!Partitura.TryGet(out LoadingScreenController loadingScreenController))
            {
                return;
            }

            loadingScreenController.FailActiveSession();
        }

        /// <summary>
        ///     ステージシーンのロード完了とシーン参照登録完了を待機します。
        /// </summary>
        /// <param name="stageSceneName"> ステージシーン名です。 </param>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 準備完了した場合はtrue。 </returns>
        private static async UniTask<bool> WaitForStageSceneReadyAsync(
            string stageSceneName,
            System.Threading.CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(stageSceneName))
            {
                return false;
            }

            for (int retryCount = 0; retryCount < MAX_STAGE_READY_WAIT_FRAME; retryCount++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                Scene stageScene = SceneManager.GetSceneByName(stageSceneName);
                if (stageScene.isLoaded
                    && Partitura.TryGet(out IStageSceneInstance stageSceneInstance)
                    && stageSceneInstance != null
                    && stageSceneInstance.PlayerSpawnPointTransform != null)
                {
                    return true;
                }

                await UniTask.NextFrame(cancellationToken);
            }

            return false;
        }

        private const int MAX_STAGE_READY_WAIT_FRAME = 120;
        private readonly InGameInitializationCoordinator _initializationCoordinator = new();
        private List<IInGameInitializationModule> _modules;
    }
}
