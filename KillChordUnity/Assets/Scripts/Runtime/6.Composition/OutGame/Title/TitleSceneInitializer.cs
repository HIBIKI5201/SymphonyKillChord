using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Adaptor.OutGame.Screen;
using KillChord.Runtime.Adaptor.OutGame.Title;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.OutGame.Screen;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Composition.Persistent.Music;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.OutGame.Screen;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.Persistent.Load;
using SymphonyFramework.Attribute;
using Cysharp.Threading.Tasks;
using System;
using TMPro;
using System.Threading;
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
        private TitleStartController _titleStartController;
        private ScreenRuleData _loadedRuleData;
        private StageTreeAsset _loadedStageTreeAsset;
        private EnemyWaveDefinitionRepository _loadedEnemyWaveDefinitionRepository;
        private SaveData _loadedSaveData;
        private IMemberRepository _loadedMemberRepository;
        private IThirdPartyNoticeRepository _loadedThirdPartyNoticeRepository;
        private AudioSettingsModuleContainer _audioSettingsContainer;
        private EnvironmentSettingsModuleContainer _environmentSettingsContainer;

        private bool _isInitialized;
        private bool _isResettingSaveData;
        private EventNotificationView _eventNotificationView;
        private CancellationTokenSource _resetCancellation;
        private TitleSaveRecoveryAssembler _saveRecoveryAssembler;
        private TitleDataResetAssembler _dataResetAssembler;
        private TitleCreditDataAssembler _creditDataAssembler;
        private TitleScreenFlowAssembler _screenFlowAssembler;

        /// <summary>
        ///     セーブデータ復旧処理を担うアセンブラです。初回参照時に生成します。
        /// </summary>
        private TitleSaveRecoveryAssembler SaveRecoveryAssembler
            => _saveRecoveryAssembler ??= new TitleSaveRecoveryAssembler(this);

        /// <summary>
        ///     セーブデータリセットと開始遷移先の決定を担うアセンブラです。初回参照時に生成します。
        /// </summary>
        private TitleDataResetAssembler DataResetAssembler
            => _dataResetAssembler ??= new TitleDataResetAssembler(this, SaveRecoveryAssembler);

        /// <summary>
        ///     クレジット・使用アセット表記のロードと構築を担うアセンブラです。初回参照時に生成します。
        /// </summary>
        private TitleCreditDataAssembler CreditDataAssembler
            => _creditDataAssembler ??= new TitleCreditDataAssembler(this);

        /// <summary>
        ///     画面View・待機動画・ロードやUIイベント購読の構築と破棄を担うアセンブラです。初回参照時に生成します。
        /// </summary>
        private TitleScreenFlowAssembler ScreenFlowAssembler
            => _screenFlowAssembler ??= new TitleScreenFlowAssembler(
                this, () => _isResettingSaveData, HandleDataResetButtonClicked);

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
            _loadedSaveData = SaveDataManuscript.IsLoaded()
                ? SaveDataManuscript.Get()
                : await SaveDataManuscript.LoadAsync(loadToken);
            _loadedMemberRepository = await CreditDataAssembler.LoadMemberRepositoryAsync(loadToken);
            _loadedThirdPartyNoticeRepository = await CreditDataAssembler.LoadThirdPartyNoticeRepositoryAsync(loadToken);
            loadToken.ThrowIfCancellationRequested();
            if (!await SaveRecoveryAssembler.ApplyInitialSkillLoadoutAsync(_loadedSaveData))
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

            _outGameUIEvent = ServiceLookup.GetOrNull<OutGameUIEvent>();
            if (_outGameUIEvent == null)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] OutGameUIEvent が Partitura に登録されていません。");
                return false;
            }

            SceneTransitionController sceneTransitionController;
            if (!ScreenFlowAssembler.TryGetRequiredInstances(
                    out sceneTransitionController,
                    out _audioSettingsContainer,
                    out _environmentSettingsContainer))
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] Partitura から必要なインスタンスを取得できませんでした。");
                return false;
            }

            _eventNotificationView = ServiceLookup.GetOrNull<EventNotificationView>();
            if (_eventNotificationView == null)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] 常駐通知Viewを取得できませんでした。", this);
                return false;
            }

            _titleStartController = new(sceneTransitionController);

            if (!ScreenFlowAssembler.BuildViews(
                    root,
                    _outGameUIEvent,
                    _titleStartController,
                    _currentSceneName,
                    _targetSceneName,
                    _inputGlyphSpriteAsset,
                    _audioSettingsContainer,
                    _environmentSettingsContainer,
                    _loadedRuleData,
                    CreditDataAssembler,
                    _loadedMemberRepository,
                    _loadedThirdPartyNoticeRepository))
            {
                return false;
            }

            if (!DataResetAssembler.ApplyStartDestination(
                    ScreenFlowAssembler.TitleSceneView,
                    _loadedSaveData,
                    _titleStartController,
                    _targetSceneName,
                    _loadedStageTreeAsset,
                    _loadedEnemyWaveDefinitionRepository))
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

            LoadingScreenController loadingScreenController = ServiceLookup.GetOrNull<LoadingScreenController>();
            if (loadingScreenController == null)
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] LoadingScreenControllerを取得できませんでした。", this);
                return false;
            }

            ScreenFlowAssembler.SubscribeLoading(loadingScreenController);
            ScreenFlowAssembler.ShowBoundTitle();
            return true;
        }

#if UNITY_EDITOR
        /// <summary>
        ///     Hot Reload で UI が作り直されたら、新しい UI 要素へ View を結び直します。
        /// </summary>
        private void Update()
        {
            if (!_isInitialized
                || ScreenFlowAssembler.BoundTitleRoot == null
                || ScreenFlowAssembler.BoundTitleRoot.panel != null)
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
            ScreenFlowAssembler.UnRegisterUIEventCallbacks();
            ScreenFlowAssembler.DisposeViews();
            _isInitialized = false;
            if (!Build())
            {
                Debug.LogError($"[{nameof(TitleSceneInitializer)}] Hot Reload 後のタイトル画面を再構築できませんでした。", this);
                return;
            }

            ScreenFlowAssembler.ShowBoundTitle();
            Debug.Log($"[{nameof(TitleSceneInitializer)}] Hot Reload で作り直された UI へタイトル画面を再接続しました。", this);
        }
#endif

        /// <summary>
        ///     登録済みサービスやイベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            // 実行中の処理を止め、待機中の動画を破棄する。
            _resetCancellation?.Cancel();
            // 購読を解除する。
            ScreenFlowAssembler.UnsubscribeLoading();
            ScreenFlowAssembler.UnRegisterUIEventCallbacks();

            // 読み込んだアセットを解放し、参照を消す。
            _ruleDataKey.ReleaseLoadedAsset(this);
            _stageTreeAssetKey.ReleaseLoadedAsset(this);
            _enemyWaveDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            _loadedRuleData = null;
            _loadedStageTreeAsset = null;
            _loadedEnemyWaveDefinitionRepository = null;
            _loadedSaveData = null;
            // 生成したビューと、依存の参照を破棄する。
            ScreenFlowAssembler.DisposeViews();
            _audioSettingsContainer = null;
            _environmentSettingsContainer = null;
            _titleStartController = null;
            _outGameUIEvent = null;
            _isInitialized = false;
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
                ScreenFlowAssembler.ApplyInteractionEnabled(false);
                // リセット前の音量設定と、言語・判定オフセットを保持する。
                AudioSettingsData preservedAudioSettings = SaveRecoveryAssembler.GetPreservedAudioSettings(_audioSettingsContainer);
                EnvironmentSettingsData preservedEnvironmentSettings = SaveRecoveryAssembler.GetPreservedEnvironmentSettings();
                bool canResumeInteraction = false;
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
                _resetCancellation = cancellation;
                CancellationToken lifetimeToken = cancellation.Token;

                try
                {
                    TitleDataResetAssembler.TitleDataResetResult result = await DataResetAssembler.ExecuteResetAsync(
                        destroyCancellationToken,
                        lifetimeToken,
                        preservedAudioSettings,
                        preservedEnvironmentSettings,
                        _eventNotificationView,
                        _loadedSaveData,
                        ScreenFlowAssembler.TitleSceneView,
                        _titleStartController,
                        _targetSceneName,
                        _loadedStageTreeAsset,
                        _loadedEnemyWaveDefinitionRepository);
                    _loadedSaveData = result.LoadedSaveData;
                    canResumeInteraction = result.IsSuccess;
                }
                finally
                {
                    _resetCancellation = null;
                    _isResettingSaveData = false;
                    if (this != null && _isInitialized && !lifetimeToken.IsCancellationRequested)
                    {
                        ScreenFlowAssembler.ApplyInteractionEnabled(canResumeInteraction && !ScreenFlowAssembler.IsLoading);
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

    }
}
