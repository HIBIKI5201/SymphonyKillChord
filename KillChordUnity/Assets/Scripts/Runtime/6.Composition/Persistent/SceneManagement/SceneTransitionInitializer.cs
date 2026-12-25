using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.Persistent.Load;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Input;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Load;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.SceneManagement;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.Persistent.Load;
using KillChord.Runtime.View.Persistent.SceneManagement;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.Persistent.SceneManagement
{
    /// <summary>
    ///     シーン遷移機能の初期化を行うクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/SceneManagement/SceneTransitionInitializer")]
    public sealed class SceneTransitionInitializer : PersistentInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(SceneTransitionInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 0;

        /// <summary> 回復の基盤として使用する常駐シーン名です。 </summary>
        public string PersistentSceneName => gameObject.scene.name;

        /// <summary>
        ///     専用出撃の失敗時、常駐シーンで一つだけ手動復帰画面を所有します。
        /// </summary>
        public void ShowScenarioBattleRecovery(string inGameSceneName, params string[] ownedScenes)
        {
            _sceneTransitionController.PersistentLifetimeToken.ThrowIfCancellationRequested();
            if (_recoveryView != null) { return; }
            _recoveryInGameSceneName = inGameSceneName;
            _recoveryScenes = ownedScenes;
            if (Partitura.TryGet(out InputComposition input))
            {
                input.GetInputMapController.DisableAll();
            }
            foreach (UIDocument document in FindObjectsByType<UIDocument>())
            {
                if (Array.IndexOf(ownedScenes, document.gameObject.scene.name) >= 0) { document.enabled = false; }
            }
            _recoveryView = gameObject.AddComponent<OutGameInitializationFailureView>();
            bool isEnglish = SaveDataManuscript.IsLoaded()
                && SaveDataManuscript.Get().EnvironmentSettings.Language == GameLanguage.English;
            _recoveryView.Initialize(
                isEnglish ? "Return to Title" : "タイトルへ戻る",
                isEnglish ? "Failed to load the screen." : "画面の読み込みに失敗しました。",
                isEnglish ? "Failed to load the screen. Please try again." : "画面を読み込めませんでした。もう一度お試しください。",
                isEnglish ? "Loading…" : "読み込み中…");
            _recoveryView.OnRecoveryRequested += RecoveryRequestedHandler;
        }

        /// <summary>
        ///     シーン遷移システムを構築して登録する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            // 既に SceneTransitionController が存在する場合はそれを使用し、存在しない場合は新たに作成して登録する。
            bool hasExistingController =
                Partitura.TryGet<SceneTransitionController>(out var existingController);
            bool hasExistingLoadingController =
                Partitura.TryGet(out LoadingScreenController existingLoadingScreenController);

            if (hasExistingController || hasExistingLoadingController)
            {
                ISceneInitializationReadiness existingReadiness = ServiceLookup.GetOrNull<ISceneInitializationReadiness>();
                if (!hasExistingController
                    || !hasExistingLoadingController
                    || existingReadiness == null)
                {
                    Debug.LogError(
                        $"[{nameof(SceneTransitionInitializer)}] 既存のシーン遷移サービス登録が不完全です。",
                        this);
                    return false;
                }

                _sceneInitializationReadiness = existingReadiness;
                _sceneTransitionController = existingController;
                Partitura.Register(this, LifetimeEnum.Persistent);

                if (_loadingScreenView != null)
                {
                    _loadingScreenView.Initialize(
                        existingLoadingScreenController);
                }

                InitializeViews(existingController);
                return true;
            }

            _loadingScreenController = new LoadingScreenController(_screenFadeDuration);

            // 遷移ごとの待機時間の設定が無い場合は、全遷移で同じ最低表示時間を使う。
            ILoadingWaitTimeResolver waitTimeResolver = _loadingWaitTimeSettings != null
                ? _loadingWaitTimeSettings
                : new FixedLoadingWaitTimeResolver(_minimumLoadingScreenDisplayTime);
            _loadingOperationExecutor = new LoadingOperationExecutor(
                _loadingScreenController, waitTimeResolver);
            _sceneTransitionService = new SceneTransitionService();
            _sceneInitializationReadiness = new SceneInitializationReadinessRegistry(
                _sceneInitializationTimeoutFrameCount);
            _sceneTransitionUsecase = new SceneTransitionUseCase(
                _sceneTransitionService,
                _loadingOperationExecutor,
                _sceneInitializationReadiness);
            _persistentLifetimeCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            _sceneTransitionController = new SceneTransitionController(
                _sceneTransitionUsecase,
                _persistentLifetimeCancellation.Token, _sceneInitializationTimeoutFrameCount);

            Partitura.Register(_loadingScreenController, LifetimeEnum.Persistent);
            Partitura.Register<ILoadingSessionFactory>(_loadingScreenController, LifetimeEnum.Persistent);
            Partitura.Register<ILoadingOperationExecutor>(_loadingOperationExecutor, LifetimeEnum.Persistent);
            Partitura.Register<ISceneTransitionService>(_sceneTransitionService, LifetimeEnum.Persistent);
            Partitura.Register<ISceneInitializationReadiness>(_sceneInitializationReadiness, LifetimeEnum.Persistent);
            Partitura.Register(_sceneTransitionUsecase, LifetimeEnum.Persistent);
            Partitura.Register(_sceneTransitionController, LifetimeEnum.Persistent);
            Partitura.Register(this, LifetimeEnum.Persistent);
            _ownsRegistrations = true;

            if (_loadingScreenView == null)
            {
                Debug.LogError(
                    $"[{nameof(SceneTransitionInitializer)}] {nameof(_loadingScreenView)}が設定されていません。",
                    this);
            }
            else
            {
                _loadingScreenView.Initialize(
                    _loadingScreenController);
            }

            InitializeViews(_sceneTransitionController);
            return true;
        }

        /// <summary>
        ///     登録済みサービスを解除する。
        /// </summary>
        public override void Shutdown()
        {
            // 常駐中の処理を止め、シナリオからの出撃状態と復帰用の表示を片付ける。
            _persistentLifetimeCancellation?.Cancel();
            if (_ownsRegistrations) { _sceneTransitionController?.Dispose(); }
            ClearRecoveryView();
            // 自身の登録を解除する。登録を所有していない場合はここで終える。
            if (Partitura.TryGet(out SceneTransitionInitializer registeredInitializer)
                && ReferenceEquals(registeredInitializer, this))
            {
                Partitura.Unregister<SceneTransitionInitializer>();
            }
            if (!_ownsRegistrations)
            {
                return;
            }

            // 自身が登録したサービスだけを解除する。
            if (Partitura.TryGet(out PendingNodeTransitionState pending))
            {
                pending.Clear();
                if (Partitura.TryGet(out PendingNodeTransitionState current)
                    && ReferenceEquals(current, pending))
                {
                    Partitura.Unregister<PendingNodeTransitionState>();
                }
            }

            if (Partitura.TryGet(out SceneTransitionController registeredController)
                && ReferenceEquals(registeredController, _sceneTransitionController))
            {
                Partitura.Unregister<SceneTransitionController>();
            }

            if (Partitura.TryGet(out SceneTransitionUseCase registeredUsecase)
                && ReferenceEquals(registeredUsecase, _sceneTransitionUsecase))
            {
                Partitura.Unregister<SceneTransitionUseCase>();
            }

            if (Partitura.TryGet<ISceneTransitionService>(out var registeredService)
                && ReferenceEquals(registeredService, _sceneTransitionService))
            {
                Partitura.Unregister<ISceneTransitionService>();
            }

            if (Partitura.TryGet<ISceneInitializationReadiness>(out var registeredReadiness)
                && ReferenceEquals(registeredReadiness, _sceneInitializationReadiness))
            {
                Partitura.Unregister<ISceneInitializationReadiness>();
            }

            if (Partitura.TryGet<ILoadingOperationExecutor>(out var registeredLoadingOperationExecutor)
                && ReferenceEquals(registeredLoadingOperationExecutor, _loadingOperationExecutor))
            {
                Partitura.Unregister<ILoadingOperationExecutor>();
            }

            if (Partitura.TryGet<ILoadingSessionFactory>(out var registeredLoadingSessionFactory)
                && ReferenceEquals(registeredLoadingSessionFactory, _loadingScreenController))
            {
                Partitura.Unregister<ILoadingSessionFactory>();
            }

            if (Partitura.TryGet(out LoadingScreenController registeredLoadingScreenController)
                && ReferenceEquals(registeredLoadingScreenController, _loadingScreenController))
            {
                Partitura.Unregister<LoadingScreenController>();
            }

            // 参照を消す。
            _loadingScreenController = null;
            _loadingOperationExecutor = null;
            _sceneTransitionService = null;
            _sceneInitializationReadiness = null;
            _sceneTransitionUsecase = null;
            _sceneTransitionController = null;
            _ownsRegistrations = false;
            _persistentLifetimeCancellation?.Dispose();
            _persistentLifetimeCancellation = null;
        }

        private const int DEFAULT_SCENE_INITIALIZATION_TIMEOUT_FRAME_COUNT = 3600;
        private const string RECOVERY_TITLE_SCENE_NAME = "Title";
        private const float DEFAULT_SCREEN_FADE_DURATION = 0.3f;

        [SerializeField, Tooltip("シーン遷移中に表示するロード画面")]
        private LoadingScreenView _loadingScreenView;

        [SerializeField, Tooltip("シーン遷移確認用のデバッグView")]
        private SceneTransitionView _debugView;

        [SerializeField, Min(1), Tooltip("シーン初期化完了を待機する最大フレーム数")]
        private int _sceneInitializationTimeoutFrameCount =
            DEFAULT_SCENE_INITIALIZATION_TIMEOUT_FRAME_COUNT;

        [SerializeField, Min(0f), Tooltip("ロード画面の最低表示時間。遷移ごとの待機時間の設定が無いときだけ使う")]
        private float _minimumLoadingScreenDisplayTime = 0.8f;

        [SerializeField, Tooltip("遷移元と遷移先の組み合わせごとのロード画面の最低表示時間の設定")]
        private LoadingWaitTimeSettings _loadingWaitTimeSettings;

        [SerializeField, Min(0f), Tooltip("ロード画面の前後で画面を暗転させる時間（秒）")]
        private float _screenFadeDuration = DEFAULT_SCREEN_FADE_DURATION;

        private OutGameInitializationFailureView _recoveryView;
        private string _recoveryInGameSceneName;
        private string[] _recoveryScenes;
        private bool _isRecovering;
        private LoadingScreenController _loadingScreenController;
        private ILoadingOperationExecutor _loadingOperationExecutor;
        private ISceneTransitionService _sceneTransitionService;
        private ISceneInitializationReadiness _sceneInitializationReadiness;
        private SceneTransitionUseCase _sceneTransitionUsecase;
        private SceneTransitionController _sceneTransitionController;
        private bool _ownsRegistrations;
        private CancellationTokenSource _persistentLifetimeCancellation;

        /// <summary>
        ///     シーン遷移を使用するViewを初期化する。
        /// </summary>
        /// <param name="controller">
        ///     シーン遷移コントローラー。
        /// </param>
        private void InitializeViews(
            SceneTransitionController controller)
        {
            if (_debugView != null)
            {
                _debugView.Initialize(controller);
            }
        }

        /// <summary>
        ///     手動復帰の二重操作を拒否し、失敗時は同じ画面で再操作を受け付けます。
        /// </summary>
        private async void RecoveryRequestedHandler()
        {
            try
            {
                if (_isRecovering || _recoveryView == null) { return; }
                SceneTransitionController transition = _sceneTransitionController;
                if (transition.PersistentLifetimeToken.IsCancellationRequested) { return; }
                _isRecovering = true;
                _recoveryView.SetBusy(true);
                try
                {
                    if (!await RecoverScenarioBattleToTitleAsync()
                        && this != null && _recoveryView != null)
                    {
                        _recoveryView.ShowRecoveryFailed();
                    }
                }
                catch (OperationCanceledException) when (transition.PersistentLifetimeToken.IsCancellationRequested)
                {
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    if (this != null && _recoveryView != null) { _recoveryView.ShowRecoveryFailed(); }
                }
                finally
                {
                    if (this != null && !transition.PersistentLifetimeToken.IsCancellationRequested)
                    {
                        _isRecovering = false;
                        if (_recoveryView != null) { _recoveryView.SetBusy(false); }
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
        ///     初期化終了を確認し、残存シーンを整理して既存の Title 導線へ戻します。
        /// </summary>
        private async Task<bool> RecoverScenarioBattleToTitleAsync()
        {
            SceneTransitionController transition = _sceneTransitionController;
            if (!await transition.SettleScenarioBattleInitializationAsync(
                    true, SceneManager.GetSceneByName(_recoveryInGameSceneName).isLoaded)) { return false; }

            string anchor = PersistentSceneName;
            foreach (string sceneName in _recoveryScenes)
            {
                if (string.IsNullOrWhiteSpace(sceneName) || !SceneManager.GetSceneByName(sceneName).isLoaded) { continue; }
                if (!await transition.UnloadAndSetActiveWithPersistentLifetimeAsync(sceneName, anchor)
                    || SceneManager.GetSceneByName(sceneName).isLoaded) { return false; }
            }
            // 専用受付を保持したまま失敗選択を整理し、Title の新しい選択を消しません。
            if (Partitura.TryGet(out PendingNodeTransitionState pending)) { pending.Clear(); }
            if (Partitura.TryGet(out SelectedBattleStageState battle)) { battle.Clear(); }
            if (Partitura.TryGet(out SelectedMissionState mission)) { mission.Clear(); }

            bool success = SceneManager.GetSceneByName(RECOVERY_TITLE_SCENE_NAME).isLoaded
                ? await transition.ReloadSceneWithPersistentLifetimeAsync(RECOVERY_TITLE_SCENE_NAME)
                : await transition.ChangeSceneWithPersistentLifetimeAsync(null, RECOVERY_TITLE_SCENE_NAME);
            transition.PersistentLifetimeToken.ThrowIfCancellationRequested();
            bool hasTitleFailureView = false;
            if (!success && SceneManager.GetSceneByName(RECOVERY_TITLE_SCENE_NAME).isLoaded)
            {
                // 初期化結果待機後も、既存の失敗画面が接続されるまでは専用受付を保持します。
                await _sceneInitializationReadiness.WaitForReadyAsync(
                    RECOVERY_TITLE_SCENE_NAME, transition.PersistentLifetimeToken);
                for (int frame = 0; frame < _sceneInitializationTimeoutFrameCount; frame++)
                {
                    transition.PersistentLifetimeToken.ThrowIfCancellationRequested();
                    foreach (OutGameInitializationFailureView view in FindObjectsByType<OutGameInitializationFailureView>())
                    {
                        if (view.isActiveAndEnabled && view.gameObject.scene.name == RECOVERY_TITLE_SCENE_NAME)
                        {
                            hasTitleFailureView = true;
                            break;
                        }
                    }
                    if (hasTitleFailureView) { break; }
                    await UniTask.NextFrame(transition.PersistentLifetimeToken);
                }
            }
            if (success || hasTitleFailureView)
            {
                transition.EndScenarioBattleSortie();
                ClearRecoveryView();
            }
            return success;
        }

        /// <summary>
        ///     専用失敗の終端または常駐終了で画面と購読を解除します。
        /// </summary>
        private void ClearRecoveryView()
        {
            if (_recoveryView != null)
            {
                _recoveryView.OnRecoveryRequested -= RecoveryRequestedHandler;
                _recoveryView.enabled = false;
                Destroy(_recoveryView);
                _recoveryView = null;
            }
            _recoveryScenes = null;
            _recoveryInGameSceneName = null;
        }

    }
}
