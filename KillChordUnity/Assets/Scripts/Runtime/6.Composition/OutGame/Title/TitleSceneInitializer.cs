using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Adaptor.OutGame.Screen;
using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Adaptor.OutGame.Title;
using KillChord.Runtime.Adaptor.Persistent.Music;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Adaptor.Persistent.Session;
using KillChord.Runtime.Application.OutGame.Screen;
using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Composition.Persistent.Music;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.OutGame.Screen;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.Title;
using KillChord.Runtime.View.Persistent.Input;
using KillChord.Runtime.View.Persistent.Layout;
using KillChord.Runtime.View.Persistent.Load;
using KillChord.Runtime.View.Persistent.Music;
using SymphonyFramework.Attribute;
using SymphonyFramework.ManuscriptModule;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.Title
{
    /// <summary>
    ///     タイトルシーンの初期化を行うクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Title/TitleSceneInitializer")]
    public sealed class TitleSceneInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(TitleSceneInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 20;

        private const string TITLE_SCREEN_NAME = "TitleContainer";
        private const string MENU_SCREEN_NAME = "MenuContainer";
        private const string CREDIT_SCREEN_NAME = "CreditContainer";
        private const string KEY_VISUAL_NAME = "KeyVisual";

        [SerializeField, Tooltip("UI Document")]
        private UIDocument _uiDocument;

        [SerializeField, SourceDataAddress, Tooltip("画面遷移ルールデータの Addressables キーです。")]
        private string _ruleDataKey;

        [Header("シーン遷移設定")]
        [SerializeField, SceneNameSelector, Tooltip("遷移元のシーン名")]
        private string _currentSceneName;

        [SerializeField, SceneNameSelector, Tooltip("遷移先のシーン名")]
        private string _targetSceneName;

        [SerializeField, SourceDataAddress, Tooltip("ステージツリー定義アセットの Addressables キーです。")]
        private string _stageTreeAssetKey = "StageTreeAsset";

        [SerializeField, SourceDataAddress, Tooltip("敵Wave定義リポジトリの Addressables キーです。")]
        private string _enemyWaveDefinitionRepositoryKey = "EnemyWaveDefinitionRepository";

        [SerializeField, Tooltip("開始案内の決定ボタンを入力機器ごとに切り替えるための入力アイコンの Sprite Asset です。未設定なら UXML の画像のままです。")]
        private TMP_SpriteAsset _inputGlyphSpriteAsset;

        private OutGameUIEvent _outGameUIEvent;
        private TitleScreenViewRegistry _titleScreenViewRegistry;
        private TitleSceneView _titleSceneView;
        private TitleIdleVideoView _idleVideoView;
        private TitleStartController _titleStartController;
        private ScreenController _screenController;
        private ScreenRuleData _loadedRuleData;
        private StageTreeAsset _loadedStageTreeAsset;
        private EnemyWaveDefinitionRepository _loadedEnemyWaveDefinitionRepository;
        private SaveData _loadedSaveData;
        private IMemberRepository _loadedMemberRepository;
        private IThirdPartyNoticeRepository _loadedThirdPartyNoticeRepository;
        private AudioSettingsModuleContainer _audioSettingsContainer;
        private EnvironmentSettingsModuleContainer _environmentSettingsContainer;
        private VolumeSettingsTabView _volumeSettingsTabView;
        private LanguageSettingsTabView _languageSettingsTabView;

        private bool _isInitialized;
        private bool _isSubscribed;
        private bool _isLoadingSubscribed;
        private bool _isResettingSaveData;
        private LoadingScreenController _loadingScreenController;
        private EventNotificationView _eventNotificationView;
        private CancellationTokenSource _resetCancellation;
        private VisualElement _boundTitleRoot;
        private UIDocumentAspectRatioLimiter _aspectRatioLimiter;
        private VisualElementCoverFitter _keyVisualCoverFitter;

        /// <summary>
        ///     タイトル画面に必要なアセットをロードします。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(System.Threading.CancellationToken cancellationToken)
        {
            // 初期化の中断とこのモジュールの破棄の、どちらでもロードを止める。
            using System.Threading.CancellationTokenSource linkedCts = CreateLinkedCancellationTokenSource(cancellationToken);
            System.Threading.CancellationToken loadToken = linkedCts.Token;
            _loadedRuleData = await _ruleDataKey.LoadAssetAsync<ScreenRuleData>(this, loadToken);
            _loadedStageTreeAsset =
                await _stageTreeAssetKey.LoadAssetAsync<StageTreeAsset>(this, loadToken);
            _loadedEnemyWaveDefinitionRepository =
                await _enemyWaveDefinitionRepositoryKey.LoadAssetAsync<EnemyWaveDefinitionRepository>(
                    this,
                    loadToken);
            _loadedSaveData = Manuscript.IsLoaded<SaveData>()
                ? Manuscript.Get<SaveData>()
                : await Manuscript.LoadAsync<SaveData>(loadToken);
            _loadedMemberRepository = await LoadMemberRepositoryAsync(loadToken);
            _loadedThirdPartyNoticeRepository = await LoadThirdPartyNoticeRepositoryAsync(loadToken);
            loadToken.ThrowIfCancellationRequested();
            if (!await ApplyInitialSkillLoadoutAsync())
            {
                return false;
            }

            loadToken.ThrowIfCancellationRequested();
            return _loadedRuleData != null
                && _loadedStageTreeAsset != null
                && _loadedEnemyWaveDefinitionRepository != null
                && _loadedSaveData != null;
        }

        /// <summary>
        ///     タイトル画面を構築します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            if (_uiDocument == null)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] UI Document が設定されていません。");
                return false;
            }

            var root = _uiDocument.rootVisualElement;
            if (root == null)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] Root VisualElement が null です。");
                return false;
            }

            // 横長の画面でUIが引き延ばされないよう、16:9 の範囲に収める。
            _aspectRatioLimiter?.Dispose();
            _aspectRatioLimiter = new UIDocumentAspectRatioLimiter(root);

            // キービジュアルだけは画面全体を覆い、横長の画面では手前のキャラクターの上半身を軸に上下を切り取る。
            _keyVisualCoverFitter?.Dispose();
            _keyVisualCoverFitter = null;
            VisualElement keyVisual = root.Q<VisualElement>(KEY_VISUAL_NAME);
            if (keyVisual != null)
            {
                _keyVisualCoverFitter = new VisualElementCoverFitter(keyVisual,
                    KeyVisualCoverLayout.KEY_VISUAL_ASPECT_RATIO, KeyVisualCoverLayout.KEY_VISUAL_FOCUS);
            }
            else
            {
                Debug.LogWarning($"[{nameof(TitleSceneInitializer)}] {KEY_VISUAL_NAME} が見つかりません。", this);
            }

            if (!Partitura.TryGet(out _outGameUIEvent))
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] OutGameUIEvent が Partitura に登録されていません。");
                return false;
            }

            SceneTransitionController sceneTransitionController;
            if (!TryGetRequiredInstances(
                    out sceneTransitionController,
                    out _audioSettingsContainer,
                    out _environmentSettingsContainer))
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] Partitura から必要なインスタンスを取得できませんでした。");
                return false;
            }

            if (!Partitura.TryGet(out _eventNotificationView))
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] 常駐通知Viewを取得できませんでした。", this);
                return false;
            }

            _titleStartController = new(sceneTransitionController);

            var titleRoot = root.Q<VisualElement>(TITLE_SCREEN_NAME);
            var menuRoot = root.Q<VisualElement>(MENU_SCREEN_NAME);
            var creditRoot = root.Q<VisualElement>(CREDIT_SCREEN_NAME);
            if (titleRoot == null)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] タイトル画面のルート VisualElement が見つかりません。{TITLE_SCREEN_NAME}");
                return false;
            }

            if (menuRoot == null)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] メニュー画面のルート VisualElement が見つかりません。{MENU_SCREEN_NAME}");
                return false;
            }

            if (creditRoot == null)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] クレジット画面のルート VisualElement が見つかりません。{CREDIT_SCREEN_NAME}");
                return false;
            }

            _boundTitleRoot = titleRoot;
            _titleSceneView = new(titleRoot, _outGameUIEvent, _titleStartController, _currentSceneName, _targetSceneName);
            _titleSceneView.BindStartButtonGlyph(
                _inputGlyphSpriteAsset,
                _environmentSettingsContainer?.ViewModel?.IsJapaneseButtonLayout);
            InitializeIdleVideo(titleRoot);

            HierarchicalNavigationScope creditNavgationScope = new(creditRoot);

            MenuScreenView menuScreenView = new(menuRoot, _outGameUIEvent);

            // コントローラーのOptionsボタンでオプション画面を開閉できるようにする。
            // 表示中の画面だけが入力を受け付けるため、開く側と閉じる側を別々の View が担当する。
            if (Partitura.TryGet(out PlayerInputView playerInputView))
            {
                _titleSceneView.BindOptionInput(playerInputView);
                menuScreenView.BindOptionInput(playerInputView);
            }
            else
            {
                Debug.LogWarning(
                    $"[{nameof(TitleSceneInitializer)}] PlayerInputView が Partitura に登録されていません。 Optionsボタンでのオプション表示は無効になります。");
            }

            CreditScreenView creditScreenView = new(creditRoot, _outGameUIEvent, creditNavgationScope);
            _volumeSettingsTabView = new VolumeSettingsTabView(
                menuRoot,
                _audioSettingsContainer.ViewModel,
                _audioSettingsContainer.Command);
            _languageSettingsTabView = new LanguageSettingsTabView(
                menuRoot,
                _environmentSettingsContainer.ViewModel,
                _environmentSettingsContainer.Command);

            _titleScreenViewRegistry = new TitleScreenViewRegistry(_titleSceneView, menuScreenView, creditScreenView);

            BuildMemberList(creditScreenView);
            BuildThirdPartyNoticeList(creditScreenView);

            IScreenStateRepository screenStateRepository = new ScreenStateRepository();
            IScreenRuleRepository screenRuleRepository = new ScreenRuleRepository(_loadedRuleData);

            IScreenTransitionApplicable screenViewModel = new ScreenViewApplicator(_titleScreenViewRegistry);
            IScreenPresenter screenPresenter = new ScreenPresenter(screenViewModel);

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

            if (!ApplyStartDestination())
            {
                return false;
            }

            _isInitialized = true;
            return true;
        }

        /// <summary>
        ///     他モジュールとの結合と初期表示を行います。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            if (!_isInitialized)
            {
                return false;
            }

            if (!Partitura.TryGet(out _loadingScreenController))
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] LoadingScreenControllerを取得できませんでした。", this);
                return false;
            }

            if (!_isLoadingSubscribed)
            {
                _loadingScreenController.OnLoadingStarted += HandleLoadingStarted;
                _loadingScreenController.OnLoadingCompleted += HandleLoadingCompleted;
                _isLoadingSubscribed = true;
            }

            ShowBoundTitle();
            return true;
        }

#if UNITY_EDITOR
        /// <summary>
        ///     Hot Reload で UI が作り直されたら、新しい UI 要素へ View を結び直します。
        /// </summary>
        private void Update()
        {
            if (!_isInitialized || _boundTitleRoot == null || _boundTitleRoot.panel != null)
            {
                return;
            }

            RebindViews();
        }

        /// <summary>
        ///     古い View を破棄し、現在の Visual Tree から View を作り直します。
        /// </summary>
        private void RebindViews()
        {
            // 古い UI 要素に残ったコールバックを外してから作り直し、二重登録を防ぐ。
            UnRegisterUIEventCallbacks();
            DisposeViews();
            _isInitialized = false;
            if (!Build())
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] Hot Reload 後のタイトル画面を再構築できませんでした。", this);
                return;
            }

            ShowBoundTitle();
            Debug.Log($"[{nameof(TitleSceneInitializer)}] Hot Reload で作り直された UI へタイトル画面を再接続しました。", this);
        }
#endif

        /// <summary>
        ///     構築済みの View で入力を受け付け、タイトル画面を表示します。
        /// </summary>
        private void ShowBoundTitle()
        {
            ApplyInteractionEnabled(_loadingScreenController == null || !_loadingScreenController.IsLoading);
            RegisterUIEventCallbacks();
            _titleScreenViewRegistry.ResetFocusHistory();
            _screenController.ShowTitle();
        }

        /// <summary>
        ///     生成した View と待機動画を破棄します。
        /// </summary>
        private void DisposeViews()
        {
            if (_idleVideoView != null)
            {
                _idleVideoView.Shutdown();
                Destroy(_idleVideoView.gameObject);
                _idleVideoView = null;
            }

            _volumeSettingsTabView?.Dispose();
            _volumeSettingsTabView = null;
            _languageSettingsTabView?.Dispose();
            _languageSettingsTabView = null;
            _titleScreenViewRegistry?.Dispose();
            _titleScreenViewRegistry = null;
            _titleSceneView = null;
            _boundTitleRoot = null;
            _aspectRatioLimiter?.Dispose();
            _aspectRatioLimiter = null;
            _keyVisualCoverFitter?.Dispose();
            _keyVisualCoverFitter = null;
        }

        /// <summary>
        ///     登録済みサービスやイベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            // 実行中の処理を止め、待機中の動画を破棄する。
            _resetCancellation?.Cancel();
            // 購読を解除する。
            UnsubscribeLoading();
            if (_outGameUIEvent != null && _isSubscribed)
            {
                UnRegisterUIEventCallbacks();
            }

            // 読み込んだアセットを解放し、参照を消す。
            _ruleDataKey.ReleaseLoadedAsset(this);
            _stageTreeAssetKey.ReleaseLoadedAsset(this);
            _enemyWaveDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            _loadedRuleData = null;
            _loadedStageTreeAsset = null;
            _loadedEnemyWaveDefinitionRepository = null;
            _loadedSaveData = null;
            // 生成したビューと、依存の参照を破棄する。
            DisposeViews();
            _audioSettingsContainer = null;
            _environmentSettingsContainer = null;
            _titleStartController = null;
            _screenController = null;
            _outGameUIEvent = null;
            _isInitialized = false;
            _isSubscribed = false;
        }

        /// <summary>
        ///     タイトル背景のPV演出を生成し、BGMの演出倍率だけを接続します。
        /// </summary>
        private void InitializeIdleVideo(VisualElement titleRoot)
        {
            if (!Partitura.TryGet(out MusicPlayer musicPlayer))
            {
                Debug.LogWarning($"[{nameof(TitleSceneInitializer)}] BGMが取得できないためPV演出を無効にします。", this);
                return;
            }

            GameObject host = new("TitleIdleVideo");
            host.transform.SetParent(transform, false);
            _idleVideoView = host.AddComponent<TitleIdleVideoView>();
            bool initialized = _idleVideoView.Initialize(
                titleRoot,
                () => _titleSceneView != null && _titleSceneView.IsIdleVideoAllowed,
                gain =>
                {
                    if (musicPlayer != null)
                    {
                        musicPlayer.SetPresentationVolume(gain);
                    }
                },
                () => musicPlayer != null ? musicPlayer.GetVolume() : 0f,
                Path.Combine(UnityEngine.Application.streamingAssetsPath, "Title", "GamePV.mp4"));
            if (!initialized)
            {
                _idleVideoView.Shutdown();
                Destroy(host);
                _idleVideoView = null;
            }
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
            ApplyInteractionEnabled(!_isResettingSaveData);
        }

        /// <summary>
        ///     取得済みRegistryへ入力許可を適用し、例外で他のロード購読者の通知を中断させない。
        /// </summary>
        private void ApplyInteractionEnabled(bool isEnabled)
        {
            try
            {
                _titleScreenViewRegistry?.SetInteractionEnabled(isEnabled);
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
        ///    Partitura から必要なインスタンスを取得する。
        /// </summary>
        /// <param name="sceneTransitionController"></param>
        /// <param name="audioSettingsContainer"></param>
        /// <param name="environmentSettingsContainer"></param>
        /// <returns></returns>
        private bool TryGetRequiredInstances(
            out SceneTransitionController sceneTransitionController,
            out AudioSettingsModuleContainer audioSettingsContainer,
            out EnvironmentSettingsModuleContainer environmentSettingsContainer)
        {
            sceneTransitionController = null;
            audioSettingsContainer = null;
            environmentSettingsContainer = null;

            if (!Partitura.TryGet(out sceneTransitionController))
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] SceneTransitionController が Partitura に登録されていません。");
                return false;
            }

            if (!Partitura.TryGet(out audioSettingsContainer))
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] AudioSettingsModuleContainer が Partitura に登録されていません。");
                return false;
            }

            if (!Partitura.TryGet(out environmentSettingsContainer))
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] EnvironmentSettingsModuleContainer が Partitura に登録されていません。");
                return false;
            }

            return true;
        }

        /// <summary>
        ///     StreamingAssets のクレジット JSON を読み込みます。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 読み込んだリポジトリです。読み込めなかった場合は null です。 </returns>
        private async ValueTask<IMemberRepository> LoadMemberRepositoryAsync(CancellationToken cancellationToken)
        {
            // クレジットが読めなくてもタイトル画面は使えるようにするため、失敗は警告にとどめる。
            try
            {
                return await MemberJsonRepository.LoadAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[{nameof(TitleSceneInitializer)}] クレジット JSON を読み込めなかったため、クレジット画面のメンバー一覧は空になります。{exception.Message}",
                    this);
                return null;
            }
        }

        /// <summary>
        ///     読み込み済みの制作メンバー情報を、クレジット画面へ一覧として反映します。
        /// </summary>
        /// <param name="creditScreenView"> 一覧の反映先となるクレジット画面 View です。 </param>
        private void BuildMemberList(CreditScreenView creditScreenView)
        {
            if (_loadedMemberRepository == null)
            {
                return;
            }

            IMemberListPresenter memberListPresenter = new MemberListPresenter(creditScreenView);
            ShowMemberListUseCase showMemberListUseCase = new(_loadedMemberRepository, memberListPresenter);
            showMemberListUseCase.Execute();
        }

        /// <summary>
        ///     StreamingAssets のサードパーティ素材の表記 JSON を読み込みます。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 読み込んだリポジトリです。読み込めなかった場合は null です。 </returns>
        private async ValueTask<IThirdPartyNoticeRepository> LoadThirdPartyNoticeRepositoryAsync(
            CancellationToken cancellationToken)
        {
            // 使用アセットが読めなくてもタイトル画面は使えるようにするため、失敗は警告にとどめる。
            try
            {
                return await ThirdPartyNoticeJsonRepository.LoadAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[{nameof(TitleSceneInitializer)}] 使用アセットの JSON を読み込めなかったため、クレジット画面の使用アセット一覧は空になります。{exception.Message}",
                    this);
                return null;
            }
        }

        /// <summary>
        ///     読み込み済みのサードパーティ素材の表記を、クレジット画面の「使用アセット」へ一覧として反映します。
        /// </summary>
        /// <param name="creditScreenView"> 一覧の反映先となるクレジット画面 View です。 </param>
        private void BuildThirdPartyNoticeList(CreditScreenView creditScreenView)
        {
            if (_loadedThirdPartyNoticeRepository == null)
            {
                return;
            }

            IThirdPartyNoticeListPresenter noticeListPresenter = new ThirdPartyNoticeListPresenter(creditScreenView);
            ShowThirdPartyNoticeListUseCase showNoticeListUseCase = new(_loadedThirdPartyNoticeRepository, noticeListPresenter);
            showNoticeListUseCase.Execute();
        }

        /// <summary>
        ///    OutGameUIEventのコールバックを登録する。
        /// </summary>
        private void RegisterUIEventCallbacks()
        {
            if (_outGameUIEvent == null || _isSubscribed)
            {
                return;
            }

            _outGameUIEvent.OnShowTitleScreen += HandleTitleScreenShown;
            _outGameUIEvent.OnShowMenuScreen += HandleMenuScreenShown;
            _outGameUIEvent.OnShowCreditScreen += HandleCreditScreenShown;
            _outGameUIEvent.OnScreenClosed += HandleScreenClosed;
            _outGameUIEvent.OnDataResetButtonClicked += HandleDataResetButtonClicked;
            _isSubscribed = true;
        }

        /// <summary>
        ///   OutGameUIEventのコールバックを解除する。
        /// </summary>
        private void UnRegisterUIEventCallbacks()
        {
            if (_outGameUIEvent == null || !_isSubscribed)
            {
                return;
            }

            _outGameUIEvent.OnShowTitleScreen -= HandleTitleScreenShown;
            _outGameUIEvent.OnShowMenuScreen -= HandleMenuScreenShown;
            _outGameUIEvent.OnShowCreditScreen -= HandleCreditScreenShown;
            _outGameUIEvent.OnScreenClosed -= HandleScreenClosed;
            _outGameUIEvent.OnDataResetButtonClicked -= HandleDataResetButtonClicked;
            _isSubscribed = false;
        }


        /// <summary>
        ///     タイトル画面を表示する処理を行う。
        /// </summary>
        private void HandleTitleScreenShown()
        {
            _titleScreenViewRegistry.ResetFocusHistory();
            _screenController.ShowTitle();
        }

        /// <summary>
        ///    メニュー画面を表示する処理を行う。
        /// </summary>
        private void HandleMenuScreenShown()
        {
            _screenController.ShowMenu();
        }

        /// <summary>
        ///     クレジット画面を表示する処理を行う。
        /// </summary>
        private void HandleCreditScreenShown()
        {
            _screenController.ShowCredit();
        }

        /// <summary>
        ///    現在表示されている画面を閉じる処理を行う。
        /// </summary>
        private void HandleScreenClosed()
        {
            _screenController.CloseCurrent();
        }

        /// <summary>
        ///     セーブデータをリセットする処理を行う。
        /// </summary>
        private async void HandleDataResetButtonClicked()
        {
            try
            {
                if (_isResettingSaveData)
                {
                    return;
                }

                _isResettingSaveData = true;
                ApplyInteractionEnabled(false);
                // リセット前の音量設定と、言語・判定オフセットを保持する。
                AudioSettingsData preservedAudioSettings = GetPreservedAudioSettings();
                EnvironmentSettingsData preservedEnvironmentSettings = GetPreservedEnvironmentSettings();
                bool canResumeInteraction = false;
                bool resetSucceeded = false;
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
                _resetCancellation = cancellation;
                CancellationToken lifetimeToken = cancellation.Token;

                try
                {
                    await Manuscript.DeleteAsync<SaveData>();
                    lifetimeToken.ThrowIfCancellationRequested();

                    // セーブデータを消したら、前回のプレイの途中からは再開しない。
                    if (Partitura.TryGet(out IPlaySessionResumeProvider resumeProvider))
                    {
                        resumeProvider.DiscardResume();
                    }

                    // セーブデータをロードして、初期状態に戻す。
                    _loadedSaveData = await LoadSaveData();
                    lifetimeToken.ThrowIfCancellationRequested();
                    if (_loadedSaveData == null)
                    {
                        Debug.LogError(
                            $"[{nameof(TitleSceneInitializer)}] リセット後のセーブデータをロードできませんでした。",
                            this);
                        return;
                    }

                    bool initialSkillLoadoutApplied = await ApplyInitialSkillLoadoutAsync();
                    lifetimeToken.ThrowIfCancellationRequested();
                    if (!initialSkillLoadoutApplied) { return; }

                    canResumeInteraction = ApplyStartDestination();
                    resetSucceeded = canResumeInteraction;
                    if (!canResumeInteraction)
                    {
                        Debug.LogError(
                            $"[{nameof(TitleSceneInitializer)}] リセット後の遷移先を設定できませんでした。",
                            this);
                    }
                }
                catch (OperationCanceledException) when (lifetimeToken.IsCancellationRequested)
                {
                    // タイトル終了後は初期データの表示反映や成功通知へ進みません。
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
                finally
                {
                    try
                    {
                        lifetimeToken.ThrowIfCancellationRequested();
                        if (!canResumeInteraction)
                        {
                            canResumeInteraction = await TryRecoverStartDestinationAsync();
                        }
                        if (canResumeInteraction)
                        {
                            await ApplyPreservedSettingsAsync(preservedAudioSettings, preservedEnvironmentSettings);
                        }
                        lifetimeToken.ThrowIfCancellationRequested();
                        if (resetSucceeded)
                        {
                            await _eventNotificationView.ShowAsync("ui.notification.save_reset", lifetimeToken);
                        }
                    }
                    catch (OperationCanceledException) when (lifetimeToken.IsCancellationRequested)
                    {
                        // タイトル終了による取消しでは通知後の操作再開を行いません。
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception, this);
                    }
                    finally
                    {
                        _resetCancellation = null;
                        _isResettingSaveData = false;
                        if (this != null && _isInitialized && !lifetimeToken.IsCancellationRequested)
                        {
                            ApplyInteractionEnabled(canResumeInteraction
                                && (_loadingScreenController == null || !_loadingScreenController.IsLoading));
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
        ///     リセット失敗後にセーブデータと開始遷移先を復旧します。
        /// </summary>
        /// <returns> 開始操作を安全に再開できる場合はtrueです。 </returns>
        private async ValueTask<bool> TryRecoverStartDestinationAsync()
        {
            _loadedSaveData = await LoadSaveData();
            if (_loadedSaveData != null
                && await ApplyInitialSkillLoadoutAsync()
                && ApplyStartDestination())
            {
                return true;
            }

            Debug.LogError(
                $"[{nameof(TitleSceneInitializer)}] 開始遷移先を復旧できないため、タイトル操作を停止します。",
                this);
            return false;
        }

        /// <summary>
        ///     途中復帰先とチュートリアル進行状態に応じてタイトルからの遷移先を設定します。
        /// </summary>
        /// <returns> 遷移先を設定できた場合はtrueです。 </returns>
        private bool ApplyStartDestination()
        {
            if (_titleSceneView == null || _loadedSaveData == null || _titleStartController == null)
            {
                return false;
            }

            // 前回シナリオパート・バトルパートにいた場合は、そのステージの開始地点へ進む。
            // 再開に必要な選択状態は用意済みのため、ここでは消さない。
            if (Partitura.TryGet(out IPlaySessionResumeProvider resumeProvider)
                && resumeProvider.TryGetResumeDestination(out string resumeSceneName, out bool isResumeKeepLoading))
            {
                _titleSceneView.SetTargetSceneName(resumeSceneName);
                _titleStartController.SetKeepLoadingOnStart(isResumeKeepLoading);
                return true;
            }

            _titleStartController.SetKeepLoadingOnStart(false);

            // チュートリアルを始めている場合は、通常の遷移先へ進む。

            if (_loadedSaveData.Tutorial.Phase != TutorialPhase.NotStarted)
            {
                if (Partitura.TryGet(out SelectedScenarioState existingScenarioState))
                {
                    existingScenarioState.Clear();
                }

                // 初回ルートの予約が残っていても、OutGame へ持ち込まない。
                if (Partitura.TryGet(out PendingNodeTransitionState existingPendingState))
                {
                    existingPendingState.Clear();
                }

                _titleSceneView.SetTargetSceneName(_targetSceneName);
                return true;
            }

            // 初回はチュートリアルのシナリオを遷移先にする。
            if (!TryGetOpeningScenario(out ScenarioStageDefinition openingScenario, out StageTree stageTree))
            {
                Debug.LogError(
                    $"[{nameof(TitleSceneInitializer)}] 起点となるチュートリアルシナリオがありません。",
                    this);
                return false;
            }

            SelectedScenarioState selectedScenarioState = ServiceLookup.GetOrNull<SelectedScenarioState>();
            if (selectedScenarioState == null)
            {
                selectedScenarioState = new SelectedScenarioState();
                if (!Partitura.Register(selectedScenarioState, LifetimeEnum.Persistent))
                {
                    Debug.LogError(
                        $"[{nameof(TitleSceneInitializer)}] {nameof(SelectedScenarioState)} を登録できませんでした。",
                        this);
                    return false;
                }
            }

            selectedScenarioState.SelectOpeningTutorialScenario(openingScenario);
            ReserveOpeningTutorialBattle(stageTree, openingScenario);
            _titleSceneView.SetTargetSceneName(openingScenario.TargetSceneName);
            return true;
        }

        /// <summary>
        ///     初回シナリオの完了後に、OutGame を経由せずチュートリアル戦闘へ進むよう予約します。
        ///     <para> 予約できない場合は、従来どおり OutGame へ戻ってからチュートリアル戦闘を始めます。 </para>
        /// </summary>
        /// <param name="stageTree"> 初回シナリオを取得したステージツリーです。 </param>
        /// <param name="openingScenario"> 初回シナリオです。 </param>
        private void ReserveOpeningTutorialBattle(StageTree stageTree, ScenarioStageDefinition openingScenario)
        {
            if (!Partitura.TryGet(out PendingNodeTransitionState pendingState))
            {
                pendingState = new PendingNodeTransitionState();
                if (!Partitura.Register(pendingState, LifetimeEnum.Persistent))
                {
                    Debug.LogWarning(
                        $"[{nameof(TitleSceneInitializer)}] {nameof(PendingNodeTransitionState)} を登録できないため、チュートリアル戦闘は OutGame から開始します。",
                        this);
                    return;
                }
            }

            if (!OpeningTutorialRoute.TryReserveTutorialBattle(stageTree, openingScenario, pendingState, _targetSceneName))
            {
                Debug.LogWarning(
                    $"[{nameof(TitleSceneInitializer)}] チュートリアル戦闘を予約できないため、OutGame から開始します。",
                    this);
            }
        }

        /// <summary>
        ///     選択中のゲームデータから前提ノードを持たない最初のシナリオを取得します。
        /// </summary>
        /// <param name="scenarioStageDefinition"> 取得したシナリオステージです。 </param>
        /// <param name="stageTree"> 取得に使ったステージツリーです。 </param>
        /// <returns> 対象を取得できた場合はtrueです。 </returns>
        private bool TryGetOpeningScenario(out ScenarioStageDefinition scenarioStageDefinition, out StageTree stageTree)
        {
            scenarioStageDefinition = null;
            stageTree = null;
            if (_loadedStageTreeAsset == null || _loadedEnemyWaveDefinitionRepository == null)
            {
                return false;
            }

            stageTree = _loadedStageTreeAsset.Create(_loadedEnemyWaveDefinitionRepository);
            for (int i = 0; i < stageTree.Nodes.Count; i++)
            {
                StageNode node = stageTree.Nodes[i];
                if (node.Definition is ScenarioStageDefinition candidate
                    && stageTree.GetPreviousIds(node.Id).Count == 0)
                {
                    scenarioStageDefinition = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     タイトルで読み込んだセーブデータへ初期解放・初期装備スキルを補完して保存する。
        ///     <para>
        ///         補完処理は常駐シーンの起動時にしか走らないため、起動後のリセットでは
        ///         タイトルのリセット操作だけでなく、体験版終了後の再入場でも呼び直す。
        ///     </para>
        /// </summary>
        /// <returns> 補完が不要、または補完内容を保存できた場合はtrueです。 </returns>
        private async ValueTask<bool> ApplyInitialSkillLoadoutAsync()
        {
            if (_loadedSaveData == null)
            {
                return false;
            }

            InitialSkillLoadoutService initialSkillLoadoutService = ServiceLookup.GetOrNull<InitialSkillLoadoutService>();
            if (initialSkillLoadoutService == null)
            {
                Debug.LogError(
                    $"[{nameof(TitleSceneInitializer)}] {nameof(InitialSkillLoadoutService)} が取得できませんでした。",
                    this);
                return false;
            }

            int[] previousUnlockedSkillIds = (int[])_loadedSaveData.SkillUnlock.UnlockedSkillIds.Clone();
            List<int> previousEquipmentSkillIds = new(_loadedSaveData.SkillBuild.EquipmentSkillIDs);
            if (!initialSkillLoadoutService.TryApply(_loadedSaveData))
            {
                return true;
            }

            try
            {
                await Manuscript.SaveAsync<SaveData>();
                return true;
            }
            catch (Exception ex)
            {
                // 保存に失敗した補完結果をキャッシュへ残さず、次の復旧で再保存する。
                _loadedSaveData.SkillUnlock.SetUnlockedSkillIds(previousUnlockedSkillIds);
                _loadedSaveData.SkillBuild.SetEquipmentSkillIDs(previousEquipmentSkillIds);
                Debug.LogError(
                    $"[{nameof(TitleSceneInitializer)}] 初期スキルの保存中にエラーが発生しました。{ex.Message}",
                    this);
                return false;
            }
        }

        /// <summary>
        ///     ViewModel が保持している現在の音量設定値を取得する。
        ///     <para>
        ///          AudioSettingsController が保持する最新値は _loadedSaveData.AudioSettings に
        ///         反映されないため、必ずViewModel経由で取得する必要がある。
        ///     </para>
        /// </summary>
        /// <returns> 現在の音量設定を表す <see cref="AudioSettingsData"/>。 </returns>
        private AudioSettingsData GetPreservedAudioSettings()
        {
            if (_audioSettingsContainer?.ViewModel == null)
            {
                return new AudioSettingsData();
            }

            IAudioSettingsViewModel viewModel = _audioSettingsContainer.ViewModel;
            return new AudioSettingsData(
                viewModel.BgmVolume.CurrentValue,
                viewModel.SoundEffectVolume.CurrentValue,
                viewModel.VoiceVolume.CurrentValue);
        }

        /// <summary>
        ///     リセット前の環境設定の写しを取得する。セーブデータが未ロードの場合は null を返す。
        /// </summary>
        /// <returns> 現在の環境設定の写し。 </returns>
        private EnvironmentSettingsData GetPreservedEnvironmentSettings()
        {
            if (!Manuscript.IsLoaded<SaveData>())
            {
                return null;
            }

            return Manuscript.Get<SaveData>().EnvironmentSettings.Copy();
        }

        /// <summary>
        ///     リセット前に保持した音量設定と、言語・判定オフセットを、リセット後のセーブデータへ反映して保存する。
        /// </summary>
        /// <param name="preservedAudioSettings"> リセット前の音量設定。 </param>
        /// <param name="preservedEnvironmentSettings"> リセット前の環境設定。言語と判定オフセットだけを引き継ぐ。 </param>
        private async ValueTask ApplyPreservedSettingsAsync(
            AudioSettingsData preservedAudioSettings,
            EnvironmentSettingsData preservedEnvironmentSettings)
        {
            if (_loadedSaveData == null)
            {
                return;
            }

            if (preservedAudioSettings != null)
            {
                _loadedSaveData.AudioSettings.SetVolumes(
                    preservedAudioSettings.BgmVolume,
                    preservedAudioSettings.SoundEffectVolume,
                    preservedAudioSettings.VoiceVolume);
            }

            if (preservedEnvironmentSettings != null)
            {
                _loadedSaveData.EnvironmentSettings.SetLanguage(preservedEnvironmentSettings.Language);
                _loadedSaveData.EnvironmentSettings.SetRhythmOffsetSeconds(preservedEnvironmentSettings.RhythmOffsetSeconds);
            }

            try
            {
                await Manuscript.SaveAsync<SaveData>();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] 引き継ぐ設定の再保存中にエラーが発生しました。{ex.Message}");
            }
        }

        /// <summary>
        ///     セーブデータをロードする処理を行う。
        /// </summary>
        /// <returns></returns>
        private async ValueTask<SaveData> LoadSaveData()
        {
            SaveData saveData = null;
            try
            {
                saveData = Manuscript.IsLoaded<SaveData>()
                    ? Manuscript.Get<SaveData>()
                    : await Manuscript.LoadAsync<SaveData>(destroyCancellationToken);
                return saveData;
            }
            catch (OperationCanceledException)
            {
                // 画面の破棄でロードを止めたときは、エラーにしない。
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] セーブデータのロード中にエラーが発生しました。{ex.Message}");
                return null;
            }
        }
    }
}
