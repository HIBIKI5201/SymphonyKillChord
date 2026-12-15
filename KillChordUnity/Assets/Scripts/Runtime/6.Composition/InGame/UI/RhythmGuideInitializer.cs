using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Haptics;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.PostEffect;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Adaptor.Persistent.Environment;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Sequence;
using KillChord.Runtime.Composition.InGame.Target;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using KillChord.Runtime.Domain.Persistent.Experiment;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.Composition.Persistent.Experiment;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.InGame.Haptics;
using KillChord.Runtime.View.InGame.Music;
using KillChord.Runtime.View.InGame.PostEffect;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using System;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     AC風リズムガイドを初期化するモジュールです。
    /// </summary>
    [AddComponentMenu("KillChord/Composition/UI/RhythmGuideInitializer")]
    public sealed class RhythmGuideInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(RhythmGuideInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 800;

        /// <summary>
        ///     ゲームパッド振動のConfigをAddressablesから読み込む。
        ///     振動は演出用途のためoptional扱いとし、読み込みに失敗してもモジュール自体は成功として扱う。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 常にtrue（キャンセル時を除く）。 </returns>
        public override async Awaitable<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            ReleaseLoadedHapticsConfig();

            try
            {
                _loadedHapticsConfig = await _hapticsConfigKey.LoadAssetAsync<GamepadHapticsConfig>(
                    this,
                    cancellationToken);
                if (_loadedHapticsConfig == null)
                {
                    Debug.LogWarning(
                        $"[{nameof(RhythmGuideInitializer)}] ゲームパッド振動のConfigを読み込めませんでした。振動機能なしで続行します。",
                        this);
                }

                return true;
            }
            catch (OperationCanceledException)
            {
                ReleaseLoadedHapticsConfig();
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[{nameof(RhythmGuideInitializer)}] ゲームパッド振動のConfig読み込みに失敗しました。振動機能なしで続行します: {exception}",
                    this);
                ReleaseLoadedHapticsConfig();
                return true;
            }
        }

        /// <summary>
        ///     他モジュールへ結合してリズムガイドを初期化する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            if (_rhythmGuideView == null)
            {
                Debug.LogError($"[{nameof(RhythmGuideInitializer)}] リズムガイド参照が不足しています。", this);
                return false;
            }

            if (ServiceLookup.GetOrNull<MusicSyncModuleContainer>() == null
                || ServiceLookup.GetOrNull<TargetSystemModuleContainer>() == null)
            {
                Debug.LogError($"[{nameof(RhythmGuideInitializer)}] 必要なContainerが見つかりません。", this);
                return false;
            }

            if (!Initialize())
            {
                return false;
            }

            RegisterGameplayControllable();
            return true;
        }

        /// <summary>
        ///     リズムガイド機能を初期化する。
        /// </summary>
        /// <returns> 初期化に成功した場合はtrueです。 </returns>
        public bool Initialize()
        {
            Debug.Assert(_rhythmGuideView != null, "RhythmGuideView の参照が未設定です。RhythmGuideView を設定してください。");

            IMusicSyncService musicSyncService = ServiceLookup.GetOrNull<MusicSyncModuleContainer>()?.MusicSyncService;

            if (musicSyncService == null)
            {
                Debug.LogError($"[{nameof(RhythmGuideInitializer)}] {nameof(IMusicSyncService)} が見つかりません。MusicSyncInitializer が先に初期化されているか確認してください。", this);
                return false;
            }

            TargetSystemController targetingSystem = ServiceLookup.GetOrNull<TargetSystemModuleContainer>()?.TargetSystemController;

            if (targetingSystem == null)
            {
                Debug.LogError($"[{nameof(RhythmGuideInitializer)}] {nameof(TargetSystemController)} が見つかりません。TargetSystemController が登録されているか確認してください。", this);
                return false;
            }

            Partitura.TryGet(out KillChord.Runtime.Adaptor.InGame.StageSelect.SelectedBattleStageState selectedBattleStageState);

            // MissionModuleContainer自体がミッション切り替えのたびに再生成・再登録される可能性があるため、
            // Container参照ではなくServiceLocatorへの問い合わせそのものをデリゲート化し、呼び出しの都度最新状態を取得する。
            System.Func<KillChord.Runtime.Application.InGame.Mission.MissionRuntimeService> missionRuntimeServiceProvider =
                () => ServiceLookup.GetOrNull<KillChord.Runtime.Composition.InGame.Mission.MissionModuleContainer>()?.MissionRuntimeService;

            // ガイド表示と判定は、音楽同期・ターゲット状態・ミッション進行状況を参照するためPresenterへ集約する。
            RhythmGuidePresenter presenter = new RhythmGuidePresenter(
                musicSyncService,
                new RhythmGuideUseCase(),
                targetingSystem,
                missionRuntimeServiceProvider,
                selectedBattleStageState,
                GetPlayerRecoveryBeats
            );

            // 試遊で切り替えるゲージ注視の改善案（ゲージの波を小さく・1小節のゲージ）を、最初の描画の前に反映する。
            GaugeGazeExperimentSettings experimentSettings = GaugeGazeExperimentSettingsLoader.Load();
            _rhythmGuideView.SetWaveScale(
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.GaugeWaveReduction) ? _reducedWaveScale : 1f);
            _rhythmGuideView.SetOneBarGaugeMode(
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.OneBarGauge));
            _rhythmGuideView.SetStandingWave(
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.StandingWave));
            ApplyLookExperiment(experimentSettings);

            _rhythmGuideViewModel?.Dispose();
            _rhythmGuideViewModel = new RhythmGuideViewModel(_rhythmGuideView, presenter, _ringView);

            // チュートリアルの時計型のリズムUIは、ステップ進入時アクションで切り替わったときに出し入れする。
            BindRhythmClock(
                () => TutorialAttackTargetQuery.GetTargetBeatCount(
                    selectedBattleStageState, missionRuntimeServiceProvider.Invoke()));
            // 目標ステップでリズムゲージを隠す指定も、ゲージの出し入れに加える。
            BindHudVisibility();

            if (_rhythmGuidePostEffectView == null || _effectConfig == null)
            {
                Debug.LogError($"[{nameof(RhythmGuideInitializer)}] 全画面演出Viewまたは演出設定が未設定です。", this);
                return false;
            }

            PlayerModuleContainer playerModuleContainer = ServiceLookup.GetOrNull<PlayerModuleContainer>();
            IPlayerAttackSignal playerAttackSignal = playerModuleContainer?.PlayerAttackSignal;

            if (playerAttackSignal == null)
            {
                Debug.LogError($"[{nameof(RhythmGuideInitializer)}] {nameof(IPlayerAttackSignal)} が見つかりません。PlayerInitializer が先に初期化されているか確認してください。", this);
                return false;
            }

            // チュートリアルで時計型のリズムUIを出している間は、ジャストの音・演出・振動を時計の目印の判定に合わせる。
            _clockAttackSignal?.Dispose();
            _clockAttackSignal = _clockState != null
                ? new RhythmClockAttackSignal(playerAttackSignal, _clockState)
                : null;
            if (_clockAttackSignal != null)
            {
                playerAttackSignal = _clockAttackSignal;
            }

            // 攻撃PresenterからSignalへ渡された判定を購読し、演出設定に基づいて表示する。
            RhythmGuidePostEffectViewModel postEffectViewModel =
                new RhythmGuidePostEffectViewModel(_rhythmGuidePostEffectView, _effectConfig);
            _postEffectPresenter?.Dispose();
            _postEffectPresenter = new RhythmGuidePostEffectPresenter(
                playerAttackSignal,
                _rhythmGuideView,
                postEffectViewModel);

            // ジャスト回避の蒼白〜シアンのエッジ発光。ジャスト攻撃の金と対にする。
            _justDodgePostEffectPresenter?.Dispose();
            _justDodgePostEffectPresenter = playerModuleContainer.PlayerEntity != null
                ? new RhythmGuideJustDodgePostEffectPresenter(playerModuleContainer.PlayerEntity, postEffectViewModel)
                : null;

            _targetFeedbackPresenter?.Dispose();
            _targetFeedbackPresenter = new RhythmGuideTargetFeedbackPresenter(
                playerAttackSignal,
                () => TutorialAttackTargetQuery.GetTargetBeatCount(
                    selectedBattleStageState, missionRuntimeServiceProvider.Invoke()),
                _rhythmGuideView);

            // ジャスト成立時の枠線フラッシュ。判定ゾーンの色と分けて、成立したことだけを伝える。
            _justHitFeedbackPresenter?.Dispose();
            _justHitFeedbackPresenter = new RhythmGuideJustHitFeedbackPresenter(
                playerAttackSignal,
                _rhythmGuideView);

            // ゲームパッド振動は演出用途のoptional機能のため、Configが未ロードでもモジュール自体は成功させ、
            // 振動関連の生成のみスキップする。
            if (_loadedHapticsConfig == null)
            {
                Debug.LogWarning($"[{nameof(RhythmGuideInitializer)}] ゲームパッド振動のConfigが未ロードのため、振動機能なしで続行します。", this);
                return true;
            }

            IEnvironmentSettingsViewModel environmentSettingsViewModel =
                ServiceLookup.GetOrNull<EnvironmentSettingsModuleContainer>()?.ViewModel;
            if (environmentSettingsViewModel == null)
            {
                Debug.LogWarning(
                    $"[{nameof(RhythmGuideInitializer)}] 環境設定を取得できないため、振動機能なしで続行します。",
                    this);
                return true;
            }

            // ゲームパッド振動はシーン参照を必要としないため、専用シーン配置のInitializerを設けず、
            // 既にIPlayerAttackSignalを解決済みのこのInitializerへ相乗りさせている。
            _gamepadHapticsPresenter?.Dispose();
            if (_gamepadHapticsView == null)
            {
                _gamepadHapticsView = new GameObject(nameof(GamepadHapticsView)).AddComponent<GamepadHapticsView>();
            }

            _gamepadHapticsView.Initialize(_loadedHapticsConfig, environmentSettingsViewModel);
            _gamepadHapticsPresenter = new GamepadHapticsPresenter(
                playerAttackSignal,
                _gamepadHapticsView,
                () => TutorialAttackTargetQuery.GetTargetBeatCount(
                    selectedBattleStageState, missionRuntimeServiceProvider.Invoke()));

            _playerDamageHapticsPresenter?.Dispose();
            _playerDamageHapticsPresenter = null;
            CharacterEntity playerEntity = ServiceLookup.GetOrNull<PlayerModuleContainer>()?.PlayerEntity;
            if (playerEntity == null)
            {
                Debug.LogWarning(
                    $"[{nameof(RhythmGuideInitializer)}] プレイヤーのEntityを取得できないため、被弾時の振動なしで続行します。",
                    this);
                return true;
            }

            _playerDamageHapticsPresenter = new PlayerDamageHapticsPresenter(playerEntity, _gamepadHapticsView);

            return true;
        }

        /// <summary>
        ///     全画面Vignette用Presenterを破棄する。
        /// </summary>
        public override void Shutdown()
        {
            UnbindHudVisibility();
            UnbindRhythmClock();
            _rhythmGuideViewModel?.Dispose();
            _rhythmGuideViewModel = null;
            _postEffectPresenter?.Dispose();
            _postEffectPresenter = null;
            _justDodgePostEffectPresenter?.Dispose();
            _justDodgePostEffectPresenter = null;
            _targetFeedbackPresenter?.Dispose();
            _targetFeedbackPresenter = null;
            _justHitFeedbackPresenter?.Dispose();
            _justHitFeedbackPresenter = null;
            _gamepadHapticsPresenter?.Dispose();
            _gamepadHapticsPresenter = null;
            _playerDamageHapticsPresenter?.Dispose();
            _playerDamageHapticsPresenter = null;
            _clockAttackSignal?.Dispose();
            _clockAttackSignal = null;
            ReleaseLoadedHapticsConfig();
            DestroyRingView();

            if (_gamepadHapticsView != null)
            {
                Destroy(_gamepadHapticsView.gameObject);
                _gamepadHapticsView = null;
            }

            _isRegisteredToPlayDirector = false;
        }

        [Tooltip("リズムガイドView。")]
        [SerializeField] private RhythmGuideBarView _rhythmGuideView;
        [Tooltip("リズムガイドのフルスクリーン演出View。")]
        [SerializeField] private RhythmGuidePostEffectView _rhythmGuidePostEffectView;
        [Tooltip("リズムガイドの演出設定。RhythmGuideBarViewに設定した物と同じアセットを指定。")]
        [SerializeField] private RhythmGuideBarEffectConfig _effectConfig;
        [Tooltip("ゲームパッド振動ConfigのAddressablesキー。")]
        [SerializeField, SourceDataAddress] private string _hapticsConfigKey;
        [Tooltip("試遊の案（ゲージの波を小さく）で、ブロックの伸び縮みの差に掛ける倍率。")]
        [SerializeField, Range(0f, 1f)] private float _reducedWaveScale = 0.35f;
        [Tooltip("チュートリアルのメトロノーム型のリズムUIの大きさの基準（キャンバスの単位）。振り子の長さはこの1.6倍。")]
        [SerializeField, Min(40f)] private float _clockRadius = 120f;
        [Tooltip("チュートリアルのメトロノーム型のリズムUIの中心の位置。画面の下の中央から見た位置（キャンバスの単位）。")]
        [SerializeField] private Vector2 _clockPosition = new Vector2(0f, 300f);

        private bool _isRegisteredToPlayDirector;
        private RhythmGuideViewModel _rhythmGuideViewModel;
        private RhythmGuidePostEffectPresenter _postEffectPresenter;
        private RhythmGuideJustDodgePostEffectPresenter _justDodgePostEffectPresenter;
        private RhythmGuideTargetFeedbackPresenter _targetFeedbackPresenter;
        private RhythmGuideJustHitFeedbackPresenter _justHitFeedbackPresenter;
        private GamepadHapticsPresenter _gamepadHapticsPresenter;
        private PlayerDamageHapticsPresenter _playerDamageHapticsPresenter;
        private GamepadHapticsView _gamepadHapticsView;
        private GamepadHapticsConfig _loadedHapticsConfig;
        private RhythmGuideRingView _ringView;
        private bool _isRingActive;
        private RhythmClockState _clockState;
        private Func<int?> _clockTargetBeatCountProvider;
        private RhythmMetronomeView _clockView;
        private RhythmClockViewModel _clockViewModel;
        private RhythmClockAttackSignal _clockAttackSignal;
        private MissionHudVisibilityState _hudVisibilityState;

        /// <summary>
        ///     試遊で見比べるリズムUIの見た目の案を、最初の描画の前に反映する。
        /// </summary>
        /// <param name="experimentSettings"> 試遊の案の設定。 </param>
        private void ApplyLookExperiment(GaugeGazeExperimentSettings experimentSettings)
        {
            _rhythmGuideView.SetLookOptions(
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.InwardGauge),
                experimentSettings.GaugeStepsPerBar,
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.JustBarDesign));

            // スキル入力の表示の初期化で動かし済みの場合、ここでは動かない。
            if (experimentSettings.IsEnabled(GaugeGazeExperimentFeature.CenteredGauge))
            {
                _rhythmGuideView.MoveToScreenCenter();
            }

            DestroyRingView();
            bool isLargeRing = experimentSettings.IsEnabled(GaugeGazeExperimentFeature.LargeRing);
            bool isScreenEdgeRing = experimentSettings.IsEnabled(GaugeGazeExperimentFeature.ScreenEdgeRing);
            bool isHalfScreenEdgeRing = experimentSettings.IsEnabled(GaugeGazeExperimentFeature.HalfScreenEdgeRing);
            _isRingActive = isLargeRing || isScreenEdgeRing || isHalfScreenEdgeRing;
            _rhythmGuideView.SetGaugeHidden(_isRingActive);
            if (!_isRingActive)
            {
                return;
            }

            // リングは画面全体を使うため、ゲージと同じキャンバスの一番上の階層に置く。
            Canvas canvas = _rhythmGuideView.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning($"[{nameof(RhythmGuideInitializer)}] キャンバスが見つからないため、リング型の案を出せません。", this);
                _isRingActive = false;
                _rhythmGuideView.SetGaugeHidden(false);
                return;
            }

            GameObject ringObject = new GameObject(nameof(RhythmGuideRingView), typeof(RectTransform));
            ringObject.layer = _rhythmGuideView.gameObject.layer;
            ringObject.transform.SetParent(canvas.rootCanvas.transform, false);
            _ringView = ringObject.AddComponent<RhythmGuideRingView>();
            RhythmGuideRingShape shape = isHalfScreenEdgeRing
                ? RhythmGuideRingShape.HalfScreenEdge
                : isScreenEdgeRing ? RhythmGuideRingShape.ScreenEdge : RhythmGuideRingShape.LargeCircle;
            _ringView.Initialize(
                shape,
                beatCount => _rhythmGuideView.TryGetBeatColor(beatCount, out Color color) ? color : Color.white,
                _rhythmGuideView.LockedColor,
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.OneBarGauge),
                experimentSettings.GaugeStepsPerBar);
        }

        /// <summary>
        ///     ミッションの時計型のリズムUIの状態を購読し、今の状態を表示へ反映する。
        /// </summary>
        /// <param name="targetBeatCountProvider"> 今の課題の拍子を返す処理です。 </param>
        private void BindRhythmClock(Func<int?> targetBeatCountProvider)
        {
            UnbindRhythmClock();
            _clockState = ServiceLookup.GetOrNull<MissionModuleContainer>()?.RhythmClockState;
            if (_clockState == null)
            {
                return;
            }

            _clockTargetBeatCountProvider = targetBeatCountProvider;
            _clockState.OnClockModeChanged += HandleClockModeChanged;
            HandleClockModeChanged(_clockState.IsClockMode);
        }

        /// <summary>
        ///     目標ステップでUIを個別に隠す状態を購読し、今の状態をリズムゲージへ反映する。
        /// </summary>
        private void BindHudVisibility()
        {
            UnbindHudVisibility();
            _hudVisibilityState = ServiceLookup.GetOrNull<MissionModuleContainer>()?.HudVisibilityState;
            if (_hudVisibilityState == null)
            {
                return;
            }

            _hudVisibilityState.OnVisibilityChanged += ApplyGaugeVisibility;
            ApplyGaugeVisibility();
        }

        /// <summary>
        ///     目標ステップでUIを個別に隠す状態の購読を解除する。
        /// </summary>
        private void UnbindHudVisibility()
        {
            if (_hudVisibilityState == null)
            {
                return;
            }

            _hudVisibilityState.OnVisibilityChanged -= ApplyGaugeVisibility;
            _hudVisibilityState = null;
        }

        /// <summary>
        ///     時計型のリズムUIの購読を解除し、作ったViewを破棄する。
        /// </summary>
        private void UnbindRhythmClock()
        {
            if (_clockState != null)
            {
                _clockState.OnClockModeChanged -= HandleClockModeChanged;
                _clockState = null;
            }

            _clockViewModel?.Dispose();
            _clockViewModel = null;
            _clockTargetBeatCountProvider = null;
            if (_clockView != null)
            {
                Destroy(_clockView.gameObject);
                _clockView = null;
            }
        }

        /// <summary>
        ///     時計型のUIを出すかが変わったとき、時計を出し入れし、リズムゲージを隠すかを切り替える。
        /// </summary>
        /// <param name="isClockMode"> 時計型のUIを出す場合はtrue。 </param>
        private void HandleClockModeChanged(bool isClockMode)
        {
            if (isClockMode)
            {
                EnsureClockView();
            }

            ApplyGaugeVisibility();
        }

        /// <summary>
        ///     時計型のUI、リング型の案、目標ステップでの指定から、リズムゲージとリングを出すかを決めて反映する。
        /// </summary>
        private void ApplyGaugeVisibility()
        {
            bool isClockMode = _clockState != null && _clockState.IsClockMode;
            bool isGaugeAllowed = _hudVisibilityState == null
                || _hudVisibilityState.IsVisible(MissionHudElement.RhythmGauge);
            _rhythmGuideView.SetGaugeHidden(isClockMode || _isRingActive || !isGaugeAllowed);
            if (_ringView != null)
            {
                _ringView.gameObject.SetActive(!isClockMode && isGaugeAllowed);
            }
        }

        /// <summary>
        ///     時計型のリズムUIのViewを、まだなければ作る。リズムゲージと同じキャンバスの一番上の階層に置く。
        /// </summary>
        private void EnsureClockView()
        {
            if (_clockView != null || _clockState == null)
            {
                return;
            }

            Canvas canvas = _rhythmGuideView.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning($"[{nameof(RhythmGuideInitializer)}] キャンバスが見つからないため、メトロノーム型のリズムUIを出せません。", this);
                return;
            }

            GameObject clockObject = new GameObject(nameof(RhythmMetronomeView), typeof(RectTransform));
            clockObject.layer = _rhythmGuideView.gameObject.layer;
            clockObject.transform.SetParent(canvas.rootCanvas.transform, false);
            _clockView = clockObject.AddComponent<RhythmMetronomeView>();
            _clockView.Initialize(
                _clockRadius,
                _clockPosition,
                beatCount => _rhythmGuideView.TryGetBeatColor(beatCount, out Color color) ? color : Color.white);
            _clockViewModel = new RhythmClockViewModel(
                _clockView,
                new RhythmClockPresenter(_clockState, _clockTargetBeatCountProvider));
        }

        /// <summary>
        ///     リング型の案で作ったViewを破棄する。
        /// </summary>
        private void DestroyRingView()
        {
            if (_ringView == null)
            {
                return;
            }

            Destroy(_ringView.gameObject);
            _ringView = null;
        }

        /// <summary>
        ///     リズムガイドViewをゲームプレイ開始対象へ登録します。
        /// </summary>
        private void RegisterGameplayControllable()
        {
            // 再初期化で多重登録されないようにする。
            if (_isRegisteredToPlayDirector)
            {
                return;
            }

            InGamePlayDirector inGamePlayDirector = FindAnyObjectByType<InGamePlayDirector>();
            if (inGamePlayDirector == null)
            {
                Debug.LogError($"[{nameof(RhythmGuideInitializer)}] {nameof(InGamePlayDirector)} が見つかりません。", this);
                return;
            }

            inGamePlayDirector.AddGamePlayControllable(_rhythmGuideView);
            _isRegisteredToPlayDirector = true;
        }

        /// <summary>
        ///     ロード済みのゲームパッド振動ConfigとAddressablesハンドルを解放する。
        /// </summary>
        private void ReleaseLoadedHapticsConfig()
        {
            _hapticsConfigKey.ReleaseLoadedAsset(this);
            _loadedHapticsConfig = null;
        }

        /// <summary>
        ///     プレイヤーの直近の攻撃硬直の拍数を取得する。
        ///     プレイヤーの初期化順に依存しないよう、呼び出しの都度ServiceLocatorへ問い合わせる。
        /// </summary>
        /// <returns> 攻撃硬直の拍数。プレイヤーが未初期化の場合は0。 </returns>
        private static float GetPlayerRecoveryBeats()
        {
            if (!Partitura.TryGet(out PlayerModuleContainer playerModuleContainer)
                || playerModuleContainer.PlayerAttackController == null)
            {
                return 0f;
            }

            return playerModuleContainer.PlayerAttackController.CurrentRecoveryBeats;
        }
    }
}
