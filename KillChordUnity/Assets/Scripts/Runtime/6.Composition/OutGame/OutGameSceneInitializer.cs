using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.Persistent.Load;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.Utility.Collections;
using KillChord.Runtime.Utility.Constant;
using KillChord.Runtime.Utility.Diagnostics;
using KillChord.Runtime.View.OutGame.Screen;
using SymphonyFramework.AttaccaModule;
using SymphonyFramework.PartituraModule;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame
{
    /// <summary>
    ///     アウトゲーム共通 Signal を生成して公開するクラスです。
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrderConst.INITIALIZATION)]
    [AddComponentMenu("KillChord/Initializer/OutGame/OutGameSceneInitializer")]
    public sealed class OutGameSceneInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(OutGameSceneInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 0;

        /// <summary>
        ///     現在のアウトゲームシーン優先度を登録します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Init()
        {
            return Attacca.RegisterLoadedScene(
                gameObject.scene.name,
                ScenePriorityResolver.Resolve(gameObject.scene.name));
        }

        /// <summary>
        ///     アウトゲーム初期化ライフサイクルを開始します。
        /// </summary>
        private async void Start()
        {
            try
            {
                // 常駐シーンの起動前に直接再生されたシーンは、起動時のシーン整理でアンロードされるため初期化しない。
                if (!PersistentBootState.IsBootedThroughPersistentFlow)
                {
                    DevLog.Log(
                        $"[{nameof(OutGameSceneInitializer)}] 常駐シーンが未起動のため、アウトゲーム初期化を行いません。{gameObject.scene.name}");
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
                        Debug.LogError($"[{nameof(OutGameSceneInitializer)}] アウトゲーム初期化に失敗しました。", this);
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
                    if (this != null)
                    {
                        CompleteSceneInitialization(isSuccess);
                        if (!isSuccess && !destroyCancellationToken.IsCancellationRequested)
                        {
                            ShowInitializationFailure();
                        }
                    }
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
        ///     OutGame 用 Signal を生成して登録します。
        /// </summary>
        public override bool Build()
        {
            if (Partitura.TryGet(out OutGameUIEvent _))
            {
                Partitura.Unregister<OutGameUIEvent>();
            }

            _outGameUiEvent = new OutGameUIEvent();
            _isOwner = Partitura.Register(_outGameUiEvent, LifetimeEnum.Scene);
            return _isOwner;
        }

        /// <summary>
        ///     登録順の逆順でモジュールを終了します。
        /// </summary>
        private void OnDestroy()
        {
            if (_failureView != null)
            {
                _failureView.OnRecoveryRequested -= RecoveryRequestedHandler;
            }

            InitializationModuleShutdown.ShutdownAll(_modules, nameof(OutGameSceneInitializer), this);
            _modules = null;
        }

        /// <summary>
        ///     登録した Signal を解除します。
        /// </summary>
        public override void Shutdown()
        {
            if (_outGameUiEvent == null || !_isOwner)
            {
                return;
            }

            if (Partitura.TryGet(out OutGameUIEvent registeredOutGameUiEvent)
                && ReferenceEquals(registeredOutGameUiEvent, _outGameUiEvent))
            {
                Partitura.Unregister<OutGameUIEvent>();
            }

            _outGameUiEvent = null;
            _isOwner = false;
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
                    $"[{nameof(OutGameSceneInitializer)}] {nameof(ISceneInitializationReadiness)}が取得できません。",
                    this);
                return;
            }

            readiness.Complete(gameObject.scene.name, isSuccess);
        }

        /// <summary>
        ///     不完全な通常UIを無効にし、アセット不要の復帰画面を表示します。
        /// </summary>
        private void ShowInitializationFailure()
        {
            UIDocument[] documents = FindObjectsByType<UIDocument>();
            foreach (UIDocument document in documents)
            {
                if (document.gameObject.scene == gameObject.scene)
                {
                    document.enabled = false;
                }
            }

            if (_failureView != null) { return; }
            _failureView = gameObject.AddComponent<OutGameInitializationFailureView>();
            // Localization自体の初期化失敗でも復帰できるよう、ロード済みの言語設定だけを参照する。
            bool isEnglish = SaveDataManuscript.IsLoaded()
                && SaveDataManuscript.Get().EnvironmentSettings.Language == GameLanguage.English;
            string actionLabel = gameObject.scene.name == _titleSceneName
                ? isEnglish ? "Reload" : "もう一度読み込む"
                : isEnglish ? "Return to Title" : "タイトルへ戻る";
            _failureView.Initialize(
                actionLabel,
                isEnglish ? "Failed to load the screen." : "画面の読み込みに失敗しました。",
                isEnglish ? "Failed to load the screen. Please try again." : "画面を読み込めませんでした。もう一度お試しください。",
                isEnglish ? "Loading…" : "読み込み中…");
            _failureView.OnRecoveryRequested += RecoveryRequestedHandler;
        }

        /// <summary>
        ///     初期化に失敗したシーンからタイトルへ復帰します。タイトル自身の失敗時は再読み込みします。
        /// </summary>
        private async void RecoveryRequestedHandler()
        {
            try
            {
                if (_isRecovering)
                {
                    return;
                }

                // 常駐側の専用失敗処理から Title の既存画面へ委ねるまでは、独自復帰を開始しません。
                if (Partitura.TryGet(out SceneTransitionController owner)
                    && owner.HasScenarioBattleSortie) { return; }

                // 初期化失敗を受け取った元のロード処理が終了するまでは、次のロードを開始しません。
                if (Partitura.TryGet<ILoadingOperationExecutor>(out var executor)
                    && executor.IsSessionActive)
                {
                    return;
                }

                CancellationToken lifetime = Partitura.TryGet(out SceneTransitionController lifetimeOwner)
                    ? lifetimeOwner.PersistentLifetimeToken : default;
                if (lifetime.IsCancellationRequested) { return; }
                _isRecovering = true;
                _failureView.SetBusy(true);
                try
                {
                    SceneTransitionController transition = ServiceLookup.GetOrNull<SceneTransitionController>();
                    if (transition == null)
                    {
                        Debug.LogError($"[{nameof(OutGameSceneInitializer)}] シーン遷移サービスが取得できませんでした。", this);
                        _failureView.ShowRecoveryFailed();
                        return;
                    }

                    string currentSceneName = gameObject.scene.name;
                    // 復帰元の破棄後も、遷移先の初期化とロード画面の終了まで継続します。
                    bool success = currentSceneName == _titleSceneName
                        ? await transition.ReloadSceneWithPersistentLifetimeAsync(currentSceneName)
                        : await transition.ChangeSceneWithPersistentLifetimeAsync(currentSceneName, _titleSceneName);

                    if (!success && this != null)
                    {
                        _failureView.ShowRecoveryFailed();
                    }
                }
                catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
                {
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    if (this != null)
                    {
                        _failureView.ShowRecoveryFailed();
                    }
                }
                finally
                {
                    if (this != null && !lifetime.IsCancellationRequested)
                    {
                        _isRecovering = false;
                        _failureView.SetBusy(false);
                    }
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

        [SerializeField, Tooltip("初期化失敗時の復帰先となるタイトルシーン名です。")]
        private string _titleSceneName = "Title";

        private readonly OutGameInitializationCoordinator _initializationCoordinator = new();
        private List<IOutGameInitializationModule> _modules;
        private OutGameUIEvent _outGameUiEvent;
        private bool _isOwner;
        private OutGameInitializationFailureView _failureView;
        private bool _isRecovering;
    }
}
