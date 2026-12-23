using KillChord.Runtime.Application.Persistent.SceneManagement;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.Utility.Collections;
using KillChord.Runtime.Utility.Constant;
using KillChord.Runtime.Utility.Diagnostics;
using System;
using System.Collections.Generic;
using SymphonyFramework.AttaccaModule;
using SymphonyFramework.PartituraModule;
using UnityEngine;

namespace KillChord.Runtime.Composition.OutGame.Scenario
{
    /// <summary>
    ///     シナリオシーン専用の初期化ライフサイクルを起動するクラスです。
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrderConst.INITIALIZATION)]
    [AddComponentMenu("KillChord/Initializer/Scenario/OutGameScenarioSceneInitializer")]
    public sealed class OutGameScenarioSceneInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(OutGameScenarioSceneInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 0;

        /// <summary>
        ///     現在のシナリオシーン優先度を登録します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Init()
        {
            return Attacca.RegisterLoadedScene(
                gameObject.scene.name,
                ScenePriorityResolver.Resolve(gameObject.scene.name));
        }

        /// <summary>
        ///     シナリオシーン初期化ライフサイクルを開始します。
        /// </summary>
        private async void Start()
        {
            try
            {
                // 常駐シーンの起動前に直接再生されたシーンは、起動時のシーン整理でアンロードされるため初期化しない。
                if (!PersistentBootState.IsBootedThroughPersistentFlow)
                {
                    DevLog.Log(
                        $"[{nameof(OutGameScenarioSceneInitializer)}] 常駐シーンが未起動のため、シナリオ初期化を行いません。{gameObject.scene.name}");
                    return;
                }

                bool isSuccess = false;

                try
                {
                    _modules = CollectModules();
                    isSuccess = _modules == null
                        || _modules.Count == 0
                        || await _initializationCoordinator.InitializeAsync(
                            _modules,
                            null,
                            destroyCancellationToken);

                    if (!isSuccess)
                    {
                        Debug.LogError($"[{nameof(OutGameScenarioSceneInitializer)}] シナリオシーン初期化に失敗しました。", this);
                    }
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
            catch (OperationCanceledException)
            {
                // 中断は正常系として扱う。
            }
            catch (Exception unexpectedException)
            {
                Debug.LogException(unexpectedException);
            }
        }

        /// <summary>
        ///     登録順の逆順でモジュールを終了します。
        /// </summary>
        private void OnDestroy()
        {
            InitializationModuleShutdown.ShutdownAll(_modules, nameof(OutGameScenarioSceneInitializer), this);
            _modules = null;
        }

        /// <summary>
        ///     シーン内の初期化モジュールを収集して実行順に並べます。
        /// </summary>
        /// <returns> 実行対象モジュール一覧です。 </returns>
        private List<IOutGameInitializationModule> CollectModules()
        {
            UnityEngine.SceneManagement.Scene currentScene = gameObject.scene;
            OutGameInitializationModuleBase[] foundModules =
                FindObjectsByType<OutGameInitializationModuleBase>();
            List<IOutGameInitializationModule> modules = new(foundModules.Length);

            for (int i = 0; i < foundModules.Length; i++)
            {
                OutGameInitializationModuleBase module = foundModules[i];
                if (!module.isActiveAndEnabled || module.gameObject.scene != currentScene)
                {
                    continue;
                }

                modules.Add(module);
            }

            modules.Sort(CompareModuleOrder);
            return modules;
        }

        /// <summary>
        ///     初期化モジュールの実行順を比較します。
        /// </summary>
        /// <param name="left"> 比較する左側のモジュールです。 </param>
        /// <param name="right"> 比較する右側のモジュールです。 </param>
        /// <returns> 実行順の比較結果です。 </returns>
        private static int CompareModuleOrder(
            IOutGameInitializationModule left,
            IOutGameInitializationModule right)
        {
            return left.Order.CompareTo(right.Order);
        }

        /// <summary>
        ///     現在のシーンの初期化結果を通知します。
        /// </summary>
        /// <param name="isSuccess"> 初期化に成功した場合はtrueです。 </param>
        private void CompleteSceneInitialization(bool isSuccess)
        {
            ISceneInitializationReadiness readiness = ServiceLookup.GetOrNull<ISceneInitializationReadiness>();
            if (readiness == null)
            {
                Debug.LogError(
                    $"[{nameof(OutGameScenarioSceneInitializer)}] {nameof(ISceneInitializationReadiness)}が取得できません。",
                    this);
                return;
            }

            readiness.Complete(gameObject.scene.name, isSuccess);
        }

        private readonly OutGameInitializationCoordinator _initializationCoordinator = new();
        private List<IOutGameInitializationModule> _modules;
    }
}
