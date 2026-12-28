using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.Screen;
using KillChord.Runtime.Adaptor.Persistent.Input;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.OutGame.Screen;
using KillChord.Runtime.Composition.OutGame.Achievement;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Achievement;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Composition.Persistent.Input;
using KillChord.Runtime.Domain.OutGame.Screen;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.OutGame.Screen;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.SkillTree;
using KillChord.Runtime.View.Persistent.Input;
using KillChord.Runtime.View.Persistent.Layout;
using KillChord.Runtime.View.Persistent.Load;
using KillChord.Runtime.View.Persistent.SceneManagement;
using SymphonyFramework.Attribute;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.Screen
{
    /// <summary>
    ///     アウトゲーム画面の依存を解決するクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Screen/ScreenInitializer")]
    public sealed class ScreenInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(ScreenInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 100;

        /// <summary>
        ///     画面遷移ルールデータをロードします。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            try
            {
                _loadedScreenRuleData = await _screenRuleDataKey.LoadAssetAsync<ScreenRuleData>(this, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            return _loadedScreenRuleData != null;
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
            if (!_isInitialized)
            {
                return false;
            }

            _loadingScreenController = ServiceLookup.GetOrNull<LoadingScreenController>();
            if (_loadingScreenController == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] LoadingScreenControllerを取得できませんでした。", this);
                return false;
            }

            if (!_isLoadingSubscribed)
            {
                _loadingScreenController.OnLoadingStarted += HandleLoadingStarted;
                _loadingScreenController.OnLoadingCompleted += HandleLoadingCompleted;
                _isLoadingSubscribed = true;
            }

            if (!_isOptionInputSubscribed)
            {
                if (Partitura.TryGet(out _playerInputView))
                {
                    _playerInputView.OnOptionInput += HandleOptionInputHandler;
                    _isOptionInputSubscribed = true;
                }
                else
                {
                    Debug.LogWarning(
                        $"[{nameof(ScreenInitializer)}] PlayerInputViewを取得できませんでした。コントローラーのOptionボタンでの設定画面表示は無効になります。",
                        this);
                }
            }

            InputComposition inputComposition = ServiceLookup.GetOrNull<InputComposition>();
            if (inputComposition == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] InputCompositionを取得できませんでした。", this);
                return false;
            }

            // ホーム画面初回表示時点でOutGame入力マップ(Submit/Cancel)を有効化する。
            // 出撃/シナリオ復帰時のみ有効化されていたため、それらを経由しない初回起動時は
            // コントローラー/キーボードのCancel(Bボタン/Esc)が機能しなかった。
            inputComposition.GetInputMapController.EnableCommonWith(InputMapNames.OUT_GAME);

            ApplyInteractionEnabled(!_loadingScreenController.IsLoading);
            if (!SaveDataManuscript.IsLoaded()
                || SaveDataManuscript.Get().Tutorial.Phase >= TutorialPhase.BattleCompleted)
            {
                _screenController.ShowHome();
                _ = RefreshHeaderPointsAsync();
                NotifyAchievementHomeShown();
            }
            return true;
        }

        /// <summary>
        ///     登録済みサービスやイベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            // 購読を解除する。
            UnsubscribeLoading();
            UnsubscribeOptionInput();
            Unsubscribe();
            _isSubscribed = false;

            // 各画面の登録を解除して破棄する。
            Partitura.Unregister<SkillBuildScreenView>();
            Partitura.Unregister<SkillTreeScreenView>();
            Partitura.Unregister<StageSelectScreenView>();
            Partitura.Unregister<HomeScreenView>();
            Partitura.Unregister<SettingScreenView>();
            _achievementScreen?.Dispose();
            _achievementScreen = null;
            _screenViewRegistry?.Dispose();
            _screenViewRegistry = null;
            _aspectRatioLimiter?.Dispose();
            _aspectRatioLimiter = null;
            _inputGuideView?.Dispose();
            _inputGuideView = null;
            // 自身が登録した画面状態のリポジトリだけを解除する。
            if (_registeredScreenStateRepository != null
                && Partitura.TryGet(out IScreenStateRepository registeredRepository)
                && ReferenceEquals(registeredRepository, _registeredScreenStateRepository))
            {
                Partitura.Unregister<IScreenStateRepository>();
            }
            _registeredScreenStateRepository = null;
            _homeScreenView = null;
            _skillBuildScreenView = null;
            _skillTreeScreenView = null;
            _screenStateRepository = null;

            // 読み込んだアセットを解放する。
            _screenRuleDataKey.ReleaseLoadedAsset(this);
            _loadedScreenRuleData = null;
            _isInitialized = false;
        }

        /// <summary>
        ///     ロード開始時に登録画面の操作を禁止する。
        /// </summary>
        private void HandleLoadingStarted()
        {
            ApplyInteractionEnabled(false);
        }

        /// <summary>
        ///     ロード終了時は成否にかかわらず画面操作と現在画面のフォーカスを復元する。
        /// </summary>
        private void HandleLoadingCompleted(bool success)
        {
            ApplyInteractionEnabled(true);
            NotifyAchievementHomeShown();
        }

        /// <summary>
        ///     取得済みRegistryへ入力許可を適用し、例外で他のロード購読者の通知を中断させない。
        /// </summary>
        private void ApplyInteractionEnabled(bool isEnabled)
        {
            try
            {
                _screenViewRegistry?.SetInteractionEnabled(isEnabled);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        ///     View破棄より先にロード通知の購読を一度だけ解除する。
        /// </summary>
        private void UnsubscribeLoading()
        {
            if (_isLoadingSubscribed && _loadingScreenController != null)
            {
                _loadingScreenController.OnLoadingStarted -= HandleLoadingStarted;
                _loadingScreenController.OnLoadingCompleted -= HandleLoadingCompleted;
            }

            _isLoadingSubscribed = false;
            _loadingScreenController = null;
        }

        /// <summary>
        ///     View破棄より先にコントローラーOption入力の購読を一度だけ解除する。
        /// </summary>
        private void UnsubscribeOptionInput()
        {
            if (_isOptionInputSubscribed && _playerInputView != null)
            {
                _playerInputView.OnOptionInput -= HandleOptionInputHandler;
            }

            _isOptionInputSubscribed = false;
            _playerInputView = null;
        }

        /// <summary>
        ///     コントローラーのOptionボタン(Xboxの≡/PlayStationのOptions)で設定画面を開く。
        /// </summary>
        /// <param name="inputContext"> 入力情報。 </param>
        private void HandleOptionInputHandler(InputContext<float> inputContext)
        {
            // 押した瞬間のみ反応させる。離した際の通知では開かない。
            if (!_isInitialized || inputContext.Phase != InputActionPhase.Performed)
            {
                return;
            }

            // Cancelが先に通知された場合も、同じEsc入力で閉じた設定を開き直さない。
            if (_settingClosedFrame == Time.frameCount)
            {
                return;
            }

            // 既に設定画面を表示中の場合、連打で遷移履歴に同じ画面が積み重なってしまうため
            // 何もしない。
            if (_screenStateRepository != null
                && _screenStateRepository.TransitionState.CurrentScreenId == ScreenId.Setting)
            {
                return;
            }

            _outGameUIEvent.OnShownSettingScreen?.Invoke();
        }

        /// <summary>
        ///     システムを構築します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        private bool Initialize()
        {
            _outGameUIEvent = ServiceLookup.GetOrNull<OutGameUIEvent>();
            if (_outGameUIEvent == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] OutGameUIEvent が取得できませんでした.", this);
                return false;
            }

            if (_uiDocument == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] UIDocument が設定されていません。", this);
                return false;
            }
            if (_loadedScreenRuleData == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] ScreenRuleData が設定されていません。", this);
                return false;
            }

            _sceneTransitionController = ServiceLookup.GetOrNull<SceneTransitionController>();
            if (_sceneTransitionController == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] SceneTransitionController が取得できませんでした.", this);
                return false;
            }

            // View 層
            VisualElement rootElement = _uiDocument.rootVisualElement;

            // 横長の画面でUIが引き延ばされないよう、16:9 の範囲に収める。
            _aspectRatioLimiter?.Dispose();
            _aspectRatioLimiter = new UIDocumentAspectRatioLimiter(rootElement);

            // 画面下の操作案内を、表示言語とボタン配置の設定に合わせる。
            _inputGuideView?.Dispose();
            _inputGuideView = new OutGameInputGuideView(
                rootElement,
                ServiceLookup.GetOrNull<EnvironmentSettingsModuleContainer>()?.ViewModel?.IsJapaneseButtonLayout);

            VisualElement homeRoot = rootElement.Q<VisualElement>(HOMESCREEN_NAME);
            VisualElement stageSelectRoot = rootElement.Q<VisualElement>(STAGESELECTSCREEN_NAME);
            VisualElement skillTreeRoot = rootElement.Q<VisualElement>(SKILLTREESCREEN_NAME);
            VisualElement playerStatusRoot = skillTreeRoot.Q<VisualElement>(SKILLTREESCREEN_PLAYERSTATUS_NAME);
            VisualElement skillBuildRoot = rootElement.Q<VisualElement>(SKILLBUILDSCREEN_NAME);
            VisualElement settingRoot = rootElement.Q<VisualElement>(SETTINGSCREEN_NAME);

            // 各画面のルート要素が見つからない場合は、エラーログを出力して初期化を中断します。
            if (homeRoot == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] {HOMESCREEN_NAME} が見つかりませんでした。", this);
                return false;
            }
            if (stageSelectRoot == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] {STAGESELECTSCREEN_NAME} が見つかりませんでした。", this);
                return false;
            }
            if (skillTreeRoot == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] {SKILLTREESCREEN_NAME} が見つかりませんでした。", this);
                return false;
            }
            if (playerStatusRoot == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] {SKILLTREESCREEN_PLAYERSTATUS_NAME} が見つかりませんでした。", this);
                return false;
            }
            if (skillBuildRoot == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] {SKILLBUILDSCREEN_NAME} が見つかりませんでした。", this);
                return false;
            }
            if (settingRoot == null)
            {
                Debug.LogError($"[{nameof(ScreenInitializer)}] {SETTINGSCREEN_NAME} が見つかりませんでした。", this);
                return false;
            }

            HomeScreenView homeScreenView = new HomeScreenView(homeRoot, _outGameUIEvent);
            _homeScreenView = homeScreenView;
            _getHomePointsUseCase = new GetHomePointsUseCase(new ManuscriptSaveDataStore());
            StageSelectScreenView stageSelectScreenView = new StageSelectScreenView(stageSelectRoot, _outGameUIEvent);
            SkillTreeScreenView skillTreeScreenView = new SkillTreeScreenView(skillTreeRoot, _outGameUIEvent);
            SkillBuildScreenView skillBuildScreenView = new SkillBuildScreenView(skillBuildRoot, _outGameUIEvent, _comboHexIcon);
            _skillTreeScreenView = skillTreeScreenView;
            _skillBuildScreenView = skillBuildScreenView;
            _applicationQuitter = new ApplicationQuitter();
            SettingScreenView settingScreenView = new SettingScreenView(
                settingRoot,
                _outGameUIEvent,
                Partitura.TryGet(out PlayerInputView playerInputView) ? playerInputView : null,
                _applicationQuitter.IsQuitSupported);

            // SkillBuild 専用 Initializer から取得できるように登録する。
            Partitura.Register(skillBuildScreenView, LifetimeEnum.Persistent);
            Partitura.Register(skillTreeScreenView, LifetimeEnum.Persistent);
            // StageSelectモジュールから強制出撃中の戻る操作を制限する。
            Partitura.Register(stageSelectScreenView, LifetimeEnum.Persistent);
            // HomeCharacterPreviewInitializer から取得できるように登録する。
            Partitura.Register(homeScreenView, LifetimeEnum.Persistent);
            // SettingComposition から取得できるように登録する。
            Partitura.Register(settingScreenView, LifetimeEnum.Persistent);

            // 実績を用意できなかった場合は、ボタンを隠して実績画面を使わない。
            VisualElement achievementRoot = rootElement.Q<VisualElement>(ACHIEVEMENTSCREEN_NAME);
            _achievementScreen = achievementRoot != null
                && Partitura.TryGet(out AchievementModuleContainer achievementContainer)
                    ? new AchievementScreenAssembler(
                        achievementRoot, homeScreenView, _outGameUIEvent, achievementContainer)
                    : null;
            homeScreenView.SetAchievementButtonVisible(_achievementScreen != null);

            ScreenViewRegistry screenViewRegistry = new(
                homeScreenView,
                stageSelectScreenView,
                skillTreeScreenView,
                skillBuildScreenView,
                settingScreenView,
                _achievementScreen?.ScreenView);

            _screenViewRegistry = screenViewRegistry;
            screenViewRegistry.HideAllImmediately();

            // InfraStructure 層
            IScreenStateRepository screenStateRepository = new ScreenStateRepository();
            _screenStateRepository = screenStateRepository;
            IScreenRuleRepository screenRuleRepository = new ScreenRuleRepository(_loadedScreenRuleData);

            //  Adaptor 層
            IScreenTransitionApplicable screenViewModel = new ScreenViewApplicator(screenViewRegistry);
            IScreenPresenter screenPresenter = new ScreenPresenter(screenViewModel);

            // Application 層
            ShowScreenUseCase showScreenUseCase = new(
                screenStateRepository,
                screenRuleRepository,
                screenPresenter);

            CloseCurrentScreenUseCase closeCurrentScreenUseCase = new(
                screenStateRepository,
                screenPresenter);

            ResetToHomeScreenUseCase resetToHomeScreenUseCase = new(
                screenStateRepository,
                screenPresenter);

            _screenController = new(
                showScreenUseCase,
                closeCurrentScreenUseCase,
                resetToHomeScreenUseCase);

            if (!Partitura.TryGet(out IScreenStateRepository registeredRepository))
            {
                if (Partitura.Register<IScreenStateRepository>(screenStateRepository, LifetimeEnum.Persistent))
                {
                    _registeredScreenStateRepository = screenStateRepository;
                }
            }
            else if (!ReferenceEquals(registeredRepository, screenStateRepository))
            {
                Debug.LogWarning(
                    $"[{nameof(ScreenInitializer)}] 画面状態は登録済みのため、既存の登録を維持します。",
                    this);
            }

            _isInitialized = true;
            _isSceneTransitioning = false;
            return true;
        }

        /// <summary>
        ///     UI イベントを購読します。
        /// </summary>
        private void Subscribe()
        {
            if (!_isInitialized || _outGameUIEvent == null || _isSubscribed) { return; }
            _outGameUIEvent.OnShownHomeScreen += HandleHomeScreenShown;
            _outGameUIEvent.OnShownStageSelectionScreen += HandleStageSelectionScreenShown;
            _outGameUIEvent.OnShownSkillTreeScreen += HandleSkillTreeScreenShown;
            _outGameUIEvent.OnShownSkillBuildScreen += HandleSkillBuildScreenShown;
            _outGameUIEvent.OnShownSettingScreen += HandleSettingsShown;
            _outGameUIEvent.OnShownAchievementScreen += HandleAchievementScreenShown;
            _outGameUIEvent.OnScreenClosed += HandleScreenClosed;
            _outGameUIEvent.OnStartGame += HandleStartGame;
            _outGameUIEvent.OnReturnToTitleRequested += HandleReturnToTitleRequested;
            _outGameUIEvent.OnQuitGameRequested += HandleQuitGameRequested;
            _outGameUIEvent.OnOutGameUiVisibilityChanged += HandleOutGameUiVisibilityChanged;
            _isSubscribed = true;
        }

        /// <summary>
        ///     UI イベント購読を解除します。
        /// </summary>
        private void Unsubscribe()
        {
            if (!_isInitialized || _outGameUIEvent == null || !_isSubscribed) { return; }
            _outGameUIEvent.OnShownHomeScreen -= HandleHomeScreenShown;
            _outGameUIEvent.OnShownStageSelectionScreen -= HandleStageSelectionScreenShown;
            _outGameUIEvent.OnShownSkillTreeScreen -= HandleSkillTreeScreenShown;
            _outGameUIEvent.OnShownSkillBuildScreen -= HandleSkillBuildScreenShown;
            _outGameUIEvent.OnShownSettingScreen -= HandleSettingsShown;
            _outGameUIEvent.OnShownAchievementScreen -= HandleAchievementScreenShown;
            _outGameUIEvent.OnScreenClosed -= HandleScreenClosed;
            _outGameUIEvent.OnStartGame -= HandleStartGame;
            _outGameUIEvent.OnReturnToTitleRequested -= HandleReturnToTitleRequested;
            _outGameUIEvent.OnQuitGameRequested -= HandleQuitGameRequested;
            _outGameUIEvent.OnOutGameUiVisibilityChanged -= HandleOutGameUiVisibilityChanged;
            _isSubscribed = false;
        }

        /// <summary>
        ///     ホーム画面表示イベントを処理します。
        /// </summary>
        private void HandleHomeScreenShown()
        {
            if (IsForcedSortieMode)
            {
                _screenController.ShowStageSelect();
                return;
            }

            VisualElement rootElement = _uiDocument?.rootVisualElement;
            if (rootElement != null
                && rootElement.resolvedStyle.display == DisplayStyle.None)
            {
                // OutGame UIが非表示なら、復帰前の画面を描画せず即時に破棄する。
                _screenViewRegistry.HideAllImmediately();
            }

            _screenController.ShowHome();
            _ = RefreshHeaderPointsAsync();
            _ = ShowSaveDataRecoveryNoticeAsync();
            NotifyAchievementHomeShown();
        }

        /// <summary>
        ///     ロードが終わってホーム画面が見えている場合に、実績の評価と解除バナーの表示を求めます。
        /// </summary>
        private void NotifyAchievementHomeShown()
        {
            if (_loadingScreenController is { IsLoading: false } && _homeScreenView is { IsVisible: true })
            {
                _achievementScreen?.NotifyHomeShown();
            }
        }

        /// <summary>
        ///     セーブデータを読めず既定値で始めたときに、ホーム画面で1回だけ知らせます。
        /// </summary>
        private async UniTask ShowSaveDataRecoveryNoticeAsync()
        {
            try
            {
                if (!SaveDataRecoveryRecord.HasPending) { return; }

                // 通知を出せないときは記録を残し、次にホーム画面を開いたときに知らせる。
                if (!Partitura.TryGet(out EventNotificationView notificationView)
                    || notificationView == null
                    || notificationView.IsVisible
                    || !notificationView.isActiveAndEnabled)
                {
                    return;
                }

                SaveDataRecoveryRecord.Clear();
                await notificationView.ShowAsync(SAVE_RECOVERED_NOTIFICATION_ENTRY, destroyCancellationToken);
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
        ///     共通ヘッダーの残高を更新します。改造・研究で操作中の残高は各画面の更新処理に委ねます。
        /// </summary>
        private async UniTask RefreshHeaderPointsAsync()
        {
            HomeScreenView homeScreenView = _homeScreenView;
            try
            {
                HomePoints points = await _getHomePointsUseCase.ExecuteAsync();
                if (!_isInitialized || !ReferenceEquals(homeScreenView, _homeScreenView))
                {
                    return;
                }

                homeScreenView?.SetPoints(points.RebuildPoints, points.UnlockPoints);
                _skillBuildScreenView?.SetUnlockPoints(points.UnlockPoints);
                _skillTreeScreenView?.SetRebuildPoints(points.RebuildPoints);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        ///     ステージ選択表示イベントを処理します。
        /// </summary>
        /// <remarks>
        ///     OnStageSelectScreenCompleted はフェード完了のタイミングで StageSelectScreenView 自身が発火します。
        /// </remarks>
        private void HandleStageSelectionScreenShown()
        {
            _screenController.ShowStageSelect();
        }

        /// <summary>
        ///     スキルツリー表示イベントを処理します。
        /// </summary>
        private void HandleSkillTreeScreenShown()
        {
            if (IsForcedSortieMode) { return; }

            _screenController.ShowSkillTree();
            _ = RefreshHeaderPointsAsync();
        }

        /// <summary>
        ///     スキル選択表示イベントを処理します。
        /// </summary>
        private void HandleSkillBuildScreenShown()
        {
            if (IsForcedSortieMode) { return; }

            _screenController.ShowSkillBuild();
            _ = RefreshHeaderPointsAsync();
        }

        /// <summary>
        ///     設定表示イベントを処理します。
        /// </summary>
        private void HandleSettingsShown()
        {
            if (IsForcedSortieMode) { return; }

            _screenController.ShowSetting();
        }

        /// <summary>
        ///     実績画面表示イベントを処理します。
        /// </summary>
        private void HandleAchievementScreenShown()
        {
            if (IsForcedSortieMode) { return; }

            _screenController.ShowAchievement();
        }

        /// <summary>
        ///     画面クローズイベントを処理します。
        /// </summary>
        private void HandleScreenClosed()
        {
            if (IsForcedSortieMode) { return; }

            if (_screenStateRepository.TransitionState.CurrentScreenId == ScreenId.Setting)
            {
                _settingClosedFrame = Time.frameCount;
            }

            _screenController.CloseCurrent();
            _ = RefreshHeaderPointsAsync();
            NotifyAchievementHomeShown();
        }

        /// <summary>
        ///     インゲームへの遷移イベントを処理します。
        /// </summary>
        private async void HandleStartGame()
        {
            try
            {
                // 一度ゲーム開始処理が走った後は、二重に処理が走らないようにします。
                if (_isSceneTransitioning || _sceneTransitionController.HasScenarioBattleSortie
                    || _sceneTransitionController.PersistentLifetimeToken.IsCancellationRequested) { return; }

                SelectedBattleStageState selectedBattleStageState = ServiceLookup.GetOrNull<SelectedBattleStageState>();
                if (selectedBattleStageState == null
                    || !selectedBattleStageState.HasSelectedBattleStage
                    || string.IsNullOrWhiteSpace(selectedBattleStageState.InGameSceneName))
                {
                    Debug.LogError(
                        $"[{nameof(ScreenInitializer)}] 出撃対象のバトルステージが選択されていません。",
                        this);
                    return;
                }

                string targetSceneName = selectedBattleStageState.InGameSceneName;
                _isSceneTransitioning = true;
                string currentSceneName = gameObject.scene.name;
                try
                {
                    bool success =
                        await _sceneTransitionController
                            .ChangeSceneKeepingLoadingWithPersistentLifetimeAsync(
                                currentSceneName,
                                targetSceneName);

                    if (success)
                    {
                        return;
                    }

                    if (this == null || _sceneTransitionController.PersistentLifetimeToken.IsCancellationRequested) { return; }
                    _isSceneTransitioning = false;

                    Debug.LogError(
                        $"[{nameof(ScreenInitializer)}] インゲームシーンへの遷移に失敗しました。 SceneName: {targetSceneName}",
                        this);
                }
                catch (OperationCanceledException)
                {
                    if (this != null) { _isSceneTransitioning = false; }
                }
                catch (Exception exception)
                {
                    if (this != null) { _isSceneTransitioning = false; }
                    Debug.LogException(exception);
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
        ///     設定メニューで決定されたゲーム終了を実行する。
        /// </summary>
        private void HandleQuitGameRequested()
        {
            _applicationQuitter?.Quit();
        }

        /// <summary>
        ///     OutGameからタイトル画面へ遷移する。
        /// </summary>
        private async void HandleReturnToTitleRequested()
        {
            try
            {
                // 遷移中や、シナリオからの出撃中は受け付けない。
                if (_isSceneTransitioning || _sceneTransitionController.HasScenarioBattleSortie
                    || _sceneTransitionController.PersistentLifetimeToken.IsCancellationRequested)
                {
                    _outGameUIEvent.OnReturnToTitleRequestCompleted?.Invoke(false);
                    return;
                }

                if (string.IsNullOrWhiteSpace(_titleSceneName))
                {
                    Debug.LogError(
                        $"[{nameof(ScreenInitializer)}] タイトルシーン名が設定されていません。",
                        this);
                    _outGameUIEvent.OnReturnToTitleRequestCompleted?.Invoke(false);
                    return;
                }

                // 遷移中の状態にし、完了後も使う参照を控えておく。
                _isSceneTransitioning = true;
                string currentSceneName = gameObject.scene.name;
                string titleSceneName = _titleSceneName;
                OutGameUIEvent uiEvent = _outGameUIEvent;
                SceneTransitionController transition = _sceneTransitionController;

                // タイトルへ遷移し、成功したら完了を通知する。
                try
                {
                    bool success = await transition.ChangeSceneWithPersistentLifetimeAsync(
                        currentSceneName, titleSceneName);
                    if (success)
                    {
                        if (!transition.PersistentLifetimeToken.IsCancellationRequested)
                        {
                            uiEvent.OnReturnToTitleRequestCompleted?.Invoke(true);
                        }
                        return;
                    }

                    Debug.LogError(
                        $"[{nameof(ScreenInitializer)}] タイトル画面への遷移に失敗しました。 SceneName: {titleSceneName}");
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }

                // 失敗した場合は、破棄されていなければ再び操作できるように戻す。
                if (this == null || transition.PersistentLifetimeToken.IsCancellationRequested) { return; }
                _isSceneTransitioning = false;
                uiEvent.OnReturnToTitleRequestCompleted?.Invoke(false);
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
        ///     OutGame UIの表示状態変更イベントを処理します。
        /// </summary>
        /// <param name="isVisible">表示する場合はtrue。</param>
        private void HandleOutGameUiVisibilityChanged(bool isVisible)
        {
            if (_uiDocument == null)
            {
                return;
            }

            VisualElement rootElement = _uiDocument.rootVisualElement;
            if (rootElement == null)
            {
                return;
            }

            rootElement.style.display = isVisible
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        /// <summary> 作戦画面が強制出撃の操作制限中の場合はtrueです。 </summary>
        private bool IsForcedSortieMode =>
            Partitura.TryGet(out StageSelectScreenView screenView)
            && screenView.IsForcedSortieMode;

        private const string HOMESCREEN_NAME = "HomeContainer";
        private const string STAGESELECTSCREEN_NAME = "StageSelectContainer";
        private const string SKILLTREESCREEN_NAME = "SkillTreeContainer";
        private const string SKILLTREESCREEN_PLAYERSTATUS_NAME = "PlayerStatus";
        private const string SKILLBUILDSCREEN_NAME = "SkillBuildContainer";
        private const string SETTINGSCREEN_NAME = "SettingContainer";
        private const string ACHIEVEMENTSCREEN_NAME = "AchievementContainer";

        /// <summary> セーブデータを既定値で始めたことを知らせる通知のUICommonエントリです。 </summary>
        private const string SAVE_RECOVERED_NOTIFICATION_ENTRY = "ui.notification.save_recovered";

        [SerializeField]
        [Tooltip("画面表示に使用する UIDocument です。")]
        private UIDocument _uiDocument;

        [SerializeField]
        [Tooltip("発動コマンド表示に使う正六角形スプライト（Assets/Arts/UI/UI_hexagon.png）です。")]
        private Sprite _comboHexIcon;
        [SerializeField, SourceDataAddress, Tooltip("画面遷移ルールデータの Addressables キーです。")]
        private string _screenRuleDataKey;
        [SerializeField, SceneNameSelector, Tooltip("設定画面から戻るタイトルシーン名です。")]
        private string _titleSceneName = "Title";

        private ScreenController _screenController;
        private OutGameUIEvent _outGameUIEvent;
        private ScreenViewRegistry _screenViewRegistry;
        private SceneTransitionController _sceneTransitionController;
        private ScreenRuleData _loadedScreenRuleData;
        private HomeScreenView _homeScreenView;
        private AchievementScreenAssembler _achievementScreen;
        private SkillBuildScreenView _skillBuildScreenView;
        private SkillTreeScreenView _skillTreeScreenView;
        private GetHomePointsUseCase _getHomePointsUseCase;
        private bool _isInitialized = false;
        private bool _isSubscribed;
        private ApplicationQuitter _applicationQuitter;
        private bool _isLoadingSubscribed;
        private LoadingScreenController _loadingScreenController;
        private bool _isOptionInputSubscribed;
        private int _settingClosedFrame = -1;
        private PlayerInputView _playerInputView;
        private IScreenStateRepository _screenStateRepository;
        private IScreenStateRepository _registeredScreenStateRepository;
        private UIDocumentAspectRatioLimiter _aspectRatioLimiter;
        private OutGameInputGuideView _inputGuideView;
        private bool _isSceneTransitioning = false;

    }
}
