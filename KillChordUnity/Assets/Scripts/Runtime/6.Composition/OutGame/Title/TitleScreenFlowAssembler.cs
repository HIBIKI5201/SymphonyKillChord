using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Adaptor.OutGame.Screen;
using KillChord.Runtime.Adaptor.OutGame.Title;
using KillChord.Runtime.Application.OutGame.Screen;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Composition.Persistent.Music;
using KillChord.Runtime.InfraStructure.OutGame.Screen;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.Title;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.View.Persistent.Input;
using KillChord.Runtime.View.Persistent.Layout;
using KillChord.Runtime.View.Persistent.Music;
using SymphonyFramework.PartituraModule;
using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.Title
{
    /// <summary>
    ///     タイトルシーンの画面View・待機動画・ロードやUIイベント購読の構築と破棄を担うクラス。
    /// </summary>
    internal sealed class TitleScreenFlowAssembler
    {
        private const string TITLE_SCREEN_NAME = "TitleContainer";
        private const string MENU_SCREEN_NAME = "MenuContainer";
        private const string CREDIT_SCREEN_NAME = "CreditContainer";
        private const string KEY_VISUAL_NAME = "KeyVisual";

        private readonly UnityEngine.Component _host;
        private readonly Func<bool> _isResettingSaveDataProvider;
        private readonly Action _onDataResetButtonClicked;

        private OutGameUIEvent _outGameUIEvent;
        private TitleScreenViewRegistry _titleScreenViewRegistry;
        private TitleSceneView _titleSceneView;
        private TitleIdleVideoView _idleVideoView;
        private ScreenController _screenController;
        private VolumeSettingsTabView _volumeSettingsTabView;
        private LanguageSettingsTabView _languageSettingsTabView;
        private VisualElement _boundTitleRoot;
        private UIDocumentAspectRatioLimiter _aspectRatioLimiter;
        private VisualElementCoverFitter _keyVisualCoverFitter;
        private LoadingScreenController _loadingScreenController;
        private bool _isSubscribed;
        private bool _isLoadingSubscribed;

        /// <summary> 構築済みのタイトル画面 View です。 </summary>
        public TitleSceneView TitleSceneView => _titleSceneView;

        /// <summary> 構築済みの View が紐づくタイトル画面のルート VisualElement です。 </summary>
        public VisualElement BoundTitleRoot => _boundTitleRoot;

        /// <summary> 購読中のロード画面が読み込み中かどうかです。 </summary>
        public bool IsLoading => _loadingScreenController != null && _loadingScreenController.IsLoading;

        /// <summary> Unityオブジェクトのホストと、セーブデータリセット中の判定・ボタン押下時の処理を受け取って初期化する。 </summary>
        public TitleScreenFlowAssembler(
            UnityEngine.Component host,
            Func<bool> isResettingSaveDataProvider,
            Action onDataResetButtonClicked)
        {
            _host = host;
            _isResettingSaveDataProvider = isResettingSaveDataProvider;
            _onDataResetButtonClicked = onDataResetButtonClicked;
        }

        /// <summary> タイトル・メニュー・クレジットの各画面Viewと ScreenController を構築します。成功した場合はtrue。 </summary>
        public bool BuildViews(
            VisualElement root,
            OutGameUIEvent outGameUIEvent,
            TitleStartController titleStartController,
            string currentSceneName,
            string targetSceneName,
            TMP_SpriteAsset inputGlyphSpriteAsset,
            AudioSettingsModuleContainer audioSettingsContainer,
            EnvironmentSettingsModuleContainer environmentSettingsContainer,
            ScreenRuleData ruleData,
            TitleCreditDataAssembler creditDataAssembler,
            IMemberRepository memberRepository,
            IThirdPartyNoticeRepository thirdPartyNoticeRepository)
        {
            _outGameUIEvent = outGameUIEvent;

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
                Debug.LogWarning($"[{nameof(TitleScreenFlowAssembler)}] {KEY_VISUAL_NAME} が見つかりません。", _host);
            }
            var titleRoot = root.Q<VisualElement>(TITLE_SCREEN_NAME);
            var menuRoot = root.Q<VisualElement>(MENU_SCREEN_NAME);
            var creditRoot = root.Q<VisualElement>(CREDIT_SCREEN_NAME);
            if (titleRoot == null)
            {
                Debug.LogError($"[{nameof(TitleScreenFlowAssembler)}] タイトル画面のルート VisualElement が見つかりません。{TITLE_SCREEN_NAME}");
                return false;
            }

            if (menuRoot == null)
            {
                Debug.LogError($"[{nameof(TitleScreenFlowAssembler)}] メニュー画面のルート VisualElement が見つかりません。{MENU_SCREEN_NAME}");
                return false;
            }

            if (creditRoot == null)
            {
                Debug.LogError($"[{nameof(TitleScreenFlowAssembler)}] クレジット画面のルート VisualElement が見つかりません。{CREDIT_SCREEN_NAME}");
                return false;
            }

            _boundTitleRoot = titleRoot;
            _titleSceneView = new(titleRoot, outGameUIEvent, titleStartController, currentSceneName, targetSceneName);
            _titleSceneView.BindStartButtonGlyph(
                inputGlyphSpriteAsset,
                environmentSettingsContainer?.ViewModel?.IsJapaneseButtonLayout);
            InitializeIdleVideo(titleRoot);

            HierarchicalNavigationScope creditNavgationScope = new(creditRoot);

            MenuScreenView menuScreenView = new(menuRoot, outGameUIEvent);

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
                    $"[{nameof(TitleScreenFlowAssembler)}] PlayerInputView が Partitura に登録されていません。 Optionsボタンでのオプション表示は無効になります。");
            }

            CreditScreenView creditScreenView = new(creditRoot, outGameUIEvent, creditNavgationScope);
            _volumeSettingsTabView = new VolumeSettingsTabView(
                menuRoot,
                audioSettingsContainer.ViewModel,
                audioSettingsContainer.Command);
            _languageSettingsTabView = new LanguageSettingsTabView(
                menuRoot,
                environmentSettingsContainer.ViewModel,
                environmentSettingsContainer.Command);

            _titleScreenViewRegistry = new TitleScreenViewRegistry(_titleSceneView, menuScreenView, creditScreenView);

            creditDataAssembler.BuildMemberList(creditScreenView, memberRepository);
            creditDataAssembler.BuildThirdPartyNoticeList(creditScreenView, thirdPartyNoticeRepository);

            IScreenStateRepository screenStateRepository = new ScreenStateRepository();
            IScreenRuleRepository screenRuleRepository = new ScreenRuleRepository(ruleData);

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

            return true;
        }

        /// <summary> Partitura から必要なインスタンスを取得する。すべて取得できた場合はtrue。 </summary>
        public bool TryGetRequiredInstances(
            out SceneTransitionController sceneTransitionController,
            out AudioSettingsModuleContainer audioSettingsContainer,
            out EnvironmentSettingsModuleContainer environmentSettingsContainer)
        {
            sceneTransitionController = null;
            audioSettingsContainer = null;
            environmentSettingsContainer = null;

            sceneTransitionController = ServiceLookup.GetOrNull<SceneTransitionController>();
            if (sceneTransitionController == null)
            {
                Debug.LogError($"[{nameof(TitleScreenFlowAssembler)}] SceneTransitionController が Partitura に登録されていません。");
                return false;
            }

            audioSettingsContainer = ServiceLookup.GetOrNull<AudioSettingsModuleContainer>();
            if (audioSettingsContainer == null)
            {
                Debug.LogError($"[{nameof(TitleScreenFlowAssembler)}] AudioSettingsModuleContainer が Partitura に登録されていません。");
                return false;
            }

            environmentSettingsContainer = ServiceLookup.GetOrNull<EnvironmentSettingsModuleContainer>();
            if (environmentSettingsContainer == null)
            {
                Debug.LogError($"[{nameof(TitleScreenFlowAssembler)}] EnvironmentSettingsModuleContainer が Partitura に登録されていません。");
                return false;
            }

            return true;
        }

        /// <summary> タイトル背景のPV演出を生成し、BGMの演出倍率だけを接続します。 </summary>
        private void InitializeIdleVideo(VisualElement titleRoot)
        {
            if (!Partitura.TryGet(out MusicPlayer musicPlayer))
            {
                Debug.LogWarning($"[{nameof(TitleScreenFlowAssembler)}] BGMが取得できないためPV演出を無効にします。", _host);
                return;
            }

            GameObject host = new("TitleIdleVideo");
            host.transform.SetParent(_host.transform, false);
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
                UnityEngine.Object.Destroy(host);
                _idleVideoView = null;
            }
        }

        /// <summary> ロード通知の購読を一度だけ登録する。 </summary>
        public void SubscribeLoading(LoadingScreenController loadingScreenController)
        {
            _loadingScreenController = loadingScreenController;
            if (_isLoadingSubscribed)
            {
                return;
            }

            _loadingScreenController.OnLoadingStarted += HandleLoadingStarted;
            _loadingScreenController.OnLoadingCompleted += HandleLoadingCompleted;
            _isLoadingSubscribed = true;
        }

        /// <summary> View破棄より先にロード通知の購読を一度だけ解除する。 </summary>
        public void UnsubscribeLoading()
        {
            if (_isLoadingSubscribed && _loadingScreenController != null)
            {
                _loadingScreenController.OnLoadingStarted -= HandleLoadingStarted;
                _loadingScreenController.OnLoadingCompleted -= HandleLoadingCompleted;
            }

            _isLoadingSubscribed = false;
            _loadingScreenController = null;
        }

        /// <summary> ロード開始時に登録画面の操作を禁止する。 </summary>
        private void HandleLoadingStarted()
        {
            ApplyInteractionEnabled(false);
        }

        /// <summary> ロード終了時は成否にかかわらず画面操作と現在画面のフォーカスを復元する。 </summary>
        private void HandleLoadingCompleted(bool success)
        {
            ApplyInteractionEnabled(!_isResettingSaveDataProvider());
        }

        /// <summary> 取得済みRegistryへ入力許可を適用し、例外で他のロード購読者の通知を中断させない。 </summary>
        public void ApplyInteractionEnabled(bool isEnabled)
        {
            try
            {
                _titleScreenViewRegistry?.SetInteractionEnabled(isEnabled);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, _host);
            }
        }

        /// <summary> OutGameUIEventのコールバックを登録する。 </summary>
        public void RegisterUIEventCallbacks()
        {
            if (_outGameUIEvent == null || _isSubscribed)
            {
                return;
            }

            _outGameUIEvent.OnShowTitleScreen += HandleTitleScreenShown;
            _outGameUIEvent.OnShowMenuScreen += HandleMenuScreenShown;
            _outGameUIEvent.OnShowCreditScreen += HandleCreditScreenShown;
            _outGameUIEvent.OnScreenClosed += HandleScreenClosed;
            _outGameUIEvent.OnDataResetButtonClicked += _onDataResetButtonClicked;
            _isSubscribed = true;
        }

        /// <summary> OutGameUIEventのコールバックを解除する。 </summary>
        public void UnRegisterUIEventCallbacks()
        {
            if (_outGameUIEvent == null || !_isSubscribed)
            {
                return;
            }

            _outGameUIEvent.OnShowTitleScreen -= HandleTitleScreenShown;
            _outGameUIEvent.OnShowMenuScreen -= HandleMenuScreenShown;
            _outGameUIEvent.OnShowCreditScreen -= HandleCreditScreenShown;
            _outGameUIEvent.OnScreenClosed -= HandleScreenClosed;
            _outGameUIEvent.OnDataResetButtonClicked -= _onDataResetButtonClicked;
            _isSubscribed = false;
        }

        /// <summary> タイトル画面を表示する処理を行う。 </summary>
        private void HandleTitleScreenShown()
        {
            _titleScreenViewRegistry.ResetFocusHistory();
            _screenController.ShowTitle();
        }

        /// <summary> メニュー画面を表示する処理を行う。 </summary>
        private void HandleMenuScreenShown()
        {
            _screenController.ShowMenu();
        }

        /// <summary> クレジット画面を表示する処理を行う。 </summary>
        private void HandleCreditScreenShown()
        {
            _screenController.ShowCredit();
        }

        /// <summary> 現在表示されている画面を閉じる処理を行う。 </summary>
        private void HandleScreenClosed()
        {
            _screenController.CloseCurrent();
        }

        /// <summary> 構築済みの View で入力を受け付け、タイトル画面を表示します。 </summary>
        public void ShowBoundTitle()
        {
            ApplyInteractionEnabled(_loadingScreenController == null || !_loadingScreenController.IsLoading);
            RegisterUIEventCallbacks();
            _titleScreenViewRegistry.ResetFocusHistory();
            _screenController.ShowTitle();
        }

        /// <summary> 生成した View と待機動画を破棄します。 </summary>
        public void DisposeViews()
        {
            if (_idleVideoView != null)
            {
                _idleVideoView.Shutdown();
                UnityEngine.Object.Destroy(_idleVideoView.gameObject);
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
    }
}
