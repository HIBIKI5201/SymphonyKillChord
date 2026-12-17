using KillChord.Runtime.Adaptor;
using KillChord.Runtime.Adaptor.InGame.Animation;
using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.Player;
using KillChord.Runtime.Adaptor.InGame.Skill;
using KillChord.Runtime.Adaptor.InGame.UI;
using KillChord.Runtime.Adaptor.Persistent.Input;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Application.InGame.Player;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Sequence;
using KillChord.Runtime.Composition.InGame.Skill;
using KillChord.Runtime.Composition.InGame.Target;
using KillChord.Runtime.Composition.InGame.UI;
using KillChord.Runtime.Composition.Persistent.Camera;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Player;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.Persistent.Experiment;
using KillChord.Runtime.Domain.Persistent.Input;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Character;
using KillChord.Runtime.InfraStructure.InGame.Player;
using KillChord.Runtime.Composition.Persistent.Experiment;
using KillChord.Runtime.Utility.Collections;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.Utility.Persistent;
using KillChord.Runtime.View;
using KillChord.Runtime.View.InGame.Battle;
using KillChord.Runtime.View.InGame.Camera;
using KillChord.Runtime.View.InGame.Character;
using KillChord.Runtime.View.InGame.Player;
using KillChord.Runtime.View.InGame.Skill;
using KillChord.Runtime.View.InGame.UI;
using KillChord.Runtime.View.Persistent.Input;
using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using KillChord.Runtime.Composition.InGame.Animation;
using KillChord.Runtime.View.InGame.Animation;
using KillChord.Runtime.View.InGame.Skill.SkillUI;

namespace KillChord.Runtime.Composition.InGame.Player
{
    /// <summary>
    ///     プレイヤーに関するクラスの生成と依存関係の解決を行う初期化クラス。
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrderConst.INITIALIZATION)]
    [AddComponentMenu("KillChord/Composition/Player/PlayerInitializer")]
    public sealed class PlayerInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(PlayerInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 500;

        /// <summary> 攻撃を遮るレイヤーの既定値。Obstacle（レイヤー6）です。 </summary>
        private const int DEFAULT_ATTACK_OBSTACLE_LAYERS = 1 << 6;
        /// <summary> 攻撃の遮蔽判定でレイを通す高さの既定値（メートル）。腰の高さに合わせています。 </summary>
        private const float DEFAULT_ATTACK_OCCLUSION_RAY_HEIGHT = 1f;
        /// <summary> ジャスト回避時にBGMへローパスをかける時間（実時間・秒）。 </summary>
        private const float JUST_DODGE_LOW_PASS_SECONDS = 0.2f;
        /// <summary> ジャスト回避時のBGMローパスのカットオフ（24Hz〜24kHzの対数軸を0〜1に正規化。0.45で約540Hz）。 </summary>
        private const float JUST_DODGE_LOW_PASS_CUTOFF = 0.45f;
        /// <summary> ジャスト回避のスローモーションの長さ（秒）。ジャスト攻撃より短く鋭くする（統合レビュー 4.2）。 </summary>
        private const float JUST_DODGE_SLOW_DURATION_SECONDS = 0.13f;
        /// <summary> ジャスト回避のスローモーション中のアニメーション再生倍率。 </summary>
        private const float JUST_DODGE_SLOW_PLAYBACK_SCALE = 0.2f;
        /// <summary> ジャスト回避のスローの後、遅れを取り戻すのにかける時間（秒）。 </summary>
        private const float JUST_DODGE_CATCH_UP_DURATION_SECONDS = 0.12f;

        [SerializeField, Tooltip("プレイヤー移動設定です。")]
        private PlayerMoveSpecAsset _playerConfig;
        [SerializeField, Tooltip("プレイヤーViewプレハブです。")]
        private PlayerView _playerViewPrefab;
        [SerializeField, Tooltip("ジャスト攻撃・ジャスト回避の音波リングと光の粒のプレハブです。未設定なら出しません。")]
        private JustActionEffectView _justActionEffectPrefab;
        [SerializeField, Tooltip("入力進捗UI設定です。")]
        private SkillInputProgressUIConfig _inputProgressUIConfig;
        [SerializeField, Tooltip("プレイヤー共通のアニメーション設定です。")]
        private CharacterAnimationCatalogConfig _characterAnimationConfig;

        [SerializeField, Tooltip("プレイヤーの攻撃種別ごとのアニメーション設定です。")]
        private PlayerAttackAnimationConfig _playerAttackAnimationConfig;

        [SerializeField, Tooltip("ジャスト成立時に、プレイヤーと敵のアニメーションにかけるスローモーションの設定です。")]
        private JustSlowMotionSettings _justSlowMotionSettings = new JustSlowMotionSettings();

        [SerializeField, Tooltip("ジャスト回避（回避中に敵の攻撃が当たった）時に、プレイヤーと敵のアニメーションにかける短いスローモーションの設定です。")]
        private JustSlowMotionSettings _justDodgeSlowMotionSettings = new JustSlowMotionSettings(
            JUST_DODGE_SLOW_DURATION_SECONDS,
            JUST_DODGE_SLOW_PLAYBACK_SCALE,
            JUST_DODGE_CATCH_UP_DURATION_SECONDS);

        [SerializeField, Tooltip("モバイルスティックフリック入力です。")]
        private MobileStickFlickInput _mobileStickFlickInput;

        [SerializeField, SourceDataAddress, Tooltip("モバイルスティックのフリック判定設定の Addressables キーです。")]
        private string _mobileStickFlickInputConfigKey;
        [SerializeField, Tooltip("被弾時のエフェクトを再生するViewです。")]
        private ReusableParticleSystemView _damageEffectView;
        [SerializeField, Tooltip("プレイヤーの攻撃を遮る障害物のレイヤーです。")]
        private LayerMask _attackObstacleLayers = DEFAULT_ATTACK_OBSTACLE_LAYERS;
        [SerializeField, Tooltip("攻撃の遮蔽判定で、プレイヤーと敵の足元からレイを通す高さ（メートル）です。"), Min(0f)]
        private float _attackOcclusionRayHeight = DEFAULT_ATTACK_OCCLUSION_RAY_HEIGHT;

        [Space]
        [Header("キャラクターデータ（テスト用）")]
        [SerializeField, SourceDataAddress, Tooltip("キャラクター定義リポジトリの Addressables キーです。")]
        private string _characterRepositoryKey;
        [SerializeField, SourceDataCollection("Character"), Tooltip("プレイヤーが使用するキャラクター定義のIDです。")]
        private DataID _playerCharacterId;
        [Header("装備中スキル（テスト用）")]
        [SerializeField, SourceDataCollection("Skill"), Tooltip("テスト用装備スキルID一覧です。")]
        private DataID[] _equippedSkills;

        private CharacterDefinitionAsset _loadedPlayerData;
        private MobileStickFlickInputConfig _loadedMobileStickFlickInputConfig;

        private Action _onDodgeEndedHandler;
        private PlayerDodgeMovementApplication _dodgeMovementApplication;
        private IPlayerCharacterAnimationSignal _characterAnimationSignal;
        private PlayerAttackSignal _playerAttackSignal;
        private JustSlowMotionViewModel _justSlowMotionViewModel;
        private JustSlowMotionPresenter _justSlowMotionPresenter;
        private JustActionEffectPresenter _justActionEffectPresenter;
        private JustActionEffectView _justActionEffectView;
        private CharacterEntity _playerEntity;
        private JustDodgeJudge _justDodgeJudge;
        private IMusicSyncService _musicSyncService;
        private MissionEventController _missionEventController;
        private InGameHudInitializer _inGameHudInitializer;
        private bool _isModuleRegistered;
        private PlayerModuleContainer _moduleContainer;
        private PlayerView _player;
        private PlayerInputView _playerInputView;
        private CameraSystemView _cameraSystemView;
        private SkillView[] _skillVisuals;
        private CharacterAnimationView _characterAnimationView;

        /// <summary> プレイヤーEntityです。 </summary>
        public CharacterEntity PlayerEntity => _playerEntity;

        /// <summary> プレイヤーViewです。 </summary>
        public PlayerView PlayerView => _player;

        /// <summary> スキル入力進捗UI設定です。 </summary>
        public SkillInputProgressUIConfig SkillInputProgressUIConfig => _inputProgressUIConfig;

        /// <summary> スキルの攻撃硬直に掛ける倍率です。裏世界で攻撃硬直を変えたときだけ1以外になります。 </summary>
        private float SkillRecoveryBeatsRate => _playerConfig != null
            ? _playerConfig.GetSkillRecoveryBeatsRate(LoadExperimentSettings().AttackRecoveryBeats)
            : 1f;

        /// <summary>
        ///     ServiceLocatorへ自身を登録します。
        /// </summary>
        private void Awake()
        {
            Partitura.Register(this, LifetimeEnum.Scene);
        }

        /// <summary>
        ///     プレイヤーキャラクター定義とモバイル入力設定を非同期でロードします。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async Awaitable<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            CharacterDefinitionRepository characterRepository =
                await _characterRepositoryKey.LoadAssetAsync<CharacterDefinitionRepository>(this, cancellationToken);
            if (characterRepository == null
                || !characterRepository.TryGetAsset(new CharacterDefinitionId(_playerCharacterId.Id), out _loadedPlayerData))
            {
                Debug.LogError($"[{nameof(PlayerInitializer)}] プレイヤーキャラクター定義の解決に失敗しました。", this);
                return false;
            }

#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
            if (_mobileStickFlickInput != null)
            {
                _loadedMobileStickFlickInputConfig =
                    await _mobileStickFlickInputConfigKey.LoadAssetAsync<MobileStickFlickInputConfig>(this, cancellationToken);
                if (_loadedMobileStickFlickInputConfig == null)
                {
                    Debug.LogError(
                        $"[{nameof(PlayerInitializer)}] {nameof(MobileStickFlickInputConfig)} のロードに失敗しました。",
                        this);
                    return false;
                }
            }
#endif

            return true;
        }

        /// <summary>
        ///     プレイヤーモジュールのContainerを登録する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            // 参照とステータスボーナスを確認し、プレイヤーのビューを生成する。
            if (!ValidateBuildReferences())
            {
                return false;
            }

            if (!Partitura.TryGet(out PlayerStatusBonusModuleContainer playerStatusBonusContainer))
            {
                Debug.LogError(
                    $"[{nameof(PlayerInitializer)}] {nameof(PlayerStatusBonusModuleContainer)} が見つかりません。",
                    this);
                return false;
            }

            if (!TryInstantiatePlayerView(out Transform spawnPointTransform))
            {
                return false;
            }

            // ステータスボーナスを反映したプレイヤーのエンティティを作り、イベントを購読する。
            _playerEntity = CharacterFactory.Create(
                _loadedPlayerData,
                playerStatusBonusContainer.PlayerStatusBonus.MaxHealthMultiplier,
                playerStatusBonusContainer.PlayerStatusBonus.AttackPowerMultiplier,
                playerStatusBonusContainer.PlayerStatusBonus.CriticalChanceAddition,
                playerStatusBonusContainer.PlayerStatusBonus.CriticalMultiplierAddition);
            _playerEntity.OnDamageAvoided += HandleDamageAvoided;
            _playerEntity.OnHealthChanged += HandlePlayerHealthChanged;

            _justDodgeJudge = new JustDodgeJudge(_playerEntity, _playerConfig.JustDodgeGraceTime, () => Time.time);

            // スポーン地点に配置し、プレイヤーのコンテナを登録する。
            _player.transform.SetPositionAndRotation(
                spawnPointTransform.position,
                spawnPointTransform.rotation);
            _playerAttackSignal = new PlayerAttackSignal();
            _justSlowMotionViewModel = new JustSlowMotionViewModel(_justSlowMotionSettings, _justDodgeSlowMotionSettings);
            _moduleContainer = new PlayerModuleContainer(
                _player,
                _playerEntity,
                playerStatusBonusContainer.PlayerStatusBonus,
                _damageEffectView,
                _playerAttackSignal,
                _justSlowMotionViewModel,
                _justDodgeJudge,
                ConvertToSkillIds(_equippedSkills),
                _skillVisuals,
                SkillRecoveryBeatsRate);
            Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
            _isModuleRegistered = true;
            return _player != null && _playerEntity != null;
        }

        /// <summary>
        ///     他モジュールと結合してプレイヤーを初期化する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            SceneDependencyModuleContainer sceneDependencyContainer = ServiceLookup.GetOrNull<SceneDependencyModuleContainer>();
            if (sceneDependencyContainer == null)
            {
                Debug.LogError($"[{nameof(PlayerInitializer)}] {nameof(SceneDependencyModuleContainer)} が見つかりません。", this);
                return false;
            }

            SkillModuleContainer skillModuleContainer = ServiceLookup.GetOrNull<SkillModuleContainer>();
            if (skillModuleContainer == null ||
                skillModuleContainer.SkillController == null ||
                skillModuleContainer.PendingAttackEffectService == null)
            {
                Debug.LogError($"[{nameof(PlayerInitializer)}] {nameof(SkillModuleContainer)} が見つかりません。", this);
                return false;
            }

            Initialize(
                sceneDependencyContainer.BufferedInputBuffer,
                skillModuleContainer.SkillController,
                skillModuleContainer.PendingAttackEffectService);

            InGamePlayDirector inGamePlayDirector = FindAnyObjectByType<InGamePlayDirector>();
            if (inGamePlayDirector != null && _player != null)
            {
                inGamePlayDirector.AddGamePlayControllable(_player);
            }

            return _playerEntity != null;
        }

        /// <summary>
        ///     他モジュールと結合してPlayerViewを初期化します。
        /// </summary>
        /// <param name="bufferedInputBuffer"> 先行入力のバッファです。 </param>
        /// <param name="skillController"> スキルControllerです。 </param>
        /// <param name="pendingAttackEffectService"> スキル攻撃の演出を管理するサービスです。 </param>
        public void Initialize(
            InputBufferingQueue bufferedInputBuffer,
            SkillController skillController,
            PendingAttackEffectService pendingAttackEffectService)
        {
            if (_player == null)
            {
                Debug.LogError($"{nameof(PlayerView)} がNullです", this);
                return;
            }

            _inGameHudInitializer = ServiceLookup.GetOrNull<InGameHudInitializer>();
            if (_inGameHudInitializer == null)
            {
                Debug.LogError($"{nameof(InGameHudInitializer)} が見つかりません。シーン内に配置されていることを確認してください。", this);
                return;
            }

            _missionEventController = ServiceLookup.GetOrNull<MissionEventController>();
            if (_missionEventController != null)
            {
                _playerEntity.OnDied += HandlePlayerDied;
            }

            MusicSyncModuleContainer musicSyncContainer = ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            if (musicSyncContainer == null)
            {
                Debug.LogError($"{nameof(MusicSyncModuleContainer)} が見つかりません。", this);
                return;
            }

            MusicSyncState musicSyncState = musicSyncContainer.MusicSyncState;
            if (musicSyncState == null)
            {
                Debug.LogError($"{nameof(MusicSyncState)} が見つかりません。ServiceLocatorに登録されているか確認してください。", this);
                return;
            }

            // 裏世界で硬直を試しているときは、その値でアセットの値を上書きする。
            GaugeGazeExperimentSettings experimentSettings = LoadExperimentSettings();
            PlayerMoveSpec parameter = _playerConfig.ToDomain(musicSyncState.Bpm, experimentSettings.AttackRecoveryBeats);
            ICameraTransform cameraTransform = ServiceLookup.GetOrNull<ICameraTransform>();
            PlayerInputView inputView = ServiceLookup.GetOrNull<PlayerInputView>();
            if (cameraTransform == null || inputView == null)
            {
                Debug.LogError($"[{nameof(PlayerInitializer)}] カメラまたは入力Viewが見つかりません。", this);
                return;
            }

            // 位置リセット入力を購読する。
            _playerInputView = inputView;

            TargetSystemModuleContainer targetSystemContainer = ServiceLookup.GetOrNull<TargetSystemModuleContainer>();
            if (targetSystemContainer == null || targetSystemContainer.TargetSystemController == null)
            {
                Debug.LogError($"{nameof(TargetSystemModuleContainer)} が見つかりません。", this);
                return;
            }

            IMusicSyncService musicSyncService = musicSyncContainer.MusicSyncService;
            if (musicSyncService == null)
            {
                Debug.LogError($"{nameof(IMusicSyncService)} が見つかりません。MusicSyncInitializerが先に実行されているか確認してください。", this);
                return;
            }

            // 被弾直後の入力は拍を判定できないため、リズムタイムアウトと同じ扱いにする。
            _musicSyncService = musicSyncService;
            _playerEntity.OnDamageTaken += HandlePlayerDamageTaken;

            AttackResultViewModel attackResultViewModel = new AttackResultViewModel();
            AttackResultPresenter attackResultPresenter = new AttackResultPresenter(attackResultViewModel);
            PlayerAttackPresenter playerAttackPresenter = new PlayerAttackPresenter(_playerAttackSignal);

            // ジャスト成立時に、プレイヤーと敵のアニメーションだけをスローにする。
            _justSlowMotionPresenter?.Dispose();
            _justSlowMotionPresenter = new JustSlowMotionPresenter(_playerAttackSignal, _justSlowMotionViewModel);
            InitializeJustActionEffect();
            PlayerBattleState playerBattleState = new PlayerBattleState(_playerEntity);
            PlayerActionRestrictionState actionRestrictionState = new PlayerActionRestrictionState();
            AttackIntervalEvaluator attackIntervalEvaluator = new AttackIntervalEvaluator(_playerEntity.AttackIntervalEntity, destroyCancellationToken);
            PlayerAttackController playerAttackController = new PlayerAttackController(
                attackResultPresenter,
                playerAttackPresenter,
                playerBattleState,
                actionRestrictionState,
                skillController,
                targetSystemContainer.TargetSystemController,
                attackIntervalEvaluator,
                musicSyncService,
                musicSyncState,
                targetSystemContainer.TargetAreaQuery,
                _player.transform,
                pendingAttackEffectService,
                new AttackOcclusionView(_attackObstacleLayers, _attackOcclusionRayHeight),
                (float)parameter.AttackRotationSpeed,
                (float)parameter.AttackCooldown.Value,
                parameter.AttackRecoveryBeats,
                _playerConfig.GetMoveRecoveryRate(
                    experimentSettings.AttackRecoveryBeats,
                    experimentSettings.MoveRecoveryBeats));
            _moduleContainer.SetActionRestrictionState(actionRestrictionState);
            _moduleContainer.SetPlayerAttackController(playerAttackController);

            IHealthHudViewModel healthHudViewModel = new HealthHudViewModel(_playerEntity.CurrentHealth.Value, _playerEntity.MaxHealth.Value);
            PlayerHealthHudPresenter healthHudPresenter = new PlayerHealthHudPresenter(_playerEntity, healthHudViewModel);

            AnimationComposition animationComposition = new AnimationComposition();
            ICharacterAnimationViewContext animationContext = animationComposition.InitForPlayer(
                _characterAnimationView,
                _characterAnimationConfig,
                musicSyncState,
                _playerAttackAnimationConfig,
                _justSlowMotionViewModel);

            PlayerDodgeMovementApplication dodge = new PlayerDodgeMovementApplication(parameter);
            _dodgeMovementApplication = dodge;
            dodge.OnDodgeStarted += HandleDodgeStarted;
            dodge.OnDodgeEnded += HandleDodgeEnded;

            _onDodgeEndedHandler = () => playerAttackController.StartAttackCooldown();
            _characterAnimationSignal = (IPlayerCharacterAnimationSignal)animationContext.Signal;
            _characterAnimationSignal.OnDodgeEnded += _onDodgeEndedHandler;

            PlayerMovementApplication move = new PlayerMovementApplication(parameter);
            PlayerApplication application = new PlayerApplication(move, dodge);
            PlayerController playerMovementController = new PlayerController(application, bufferedInputBuffer);
            _moduleContainer.SetPlayerController(playerMovementController);

            PlayerInputSuppressionState inputSuppressionState = new PlayerInputSuppressionState();
            _moduleContainer.SetInputSuppressionState(inputSuppressionState);

            _player.Initialize(
                playerMovementController,
                playerAttackController,
                animationContext,
                musicSyncState,
                cameraTransform.Transform,
                inputView,
                healthHudPresenter,
                _damageEffectView,
                _playerEntity.Id,
                inputSuppressionState);

            InitializeMobileStickFlickInput(inputView);

            _inGameHudInitializer.InitializePlayerHpHud(healthHudViewModel);

#if UNITY_EDITOR
            _player.gameObject
                .AddComponent<PlayerMoveSpecDebug>()
                .SetPlayerMoveSpec(parameter);
#endif
        }
        /// <summary>
        ///     カメラの向きを指定した前方へ戻します。
        /// </summary>
        /// <param name="forward"> カメラを向ける前方(ワールド空間)です。 </param>
        private void ResetCameraOrientation(Vector3 forward)
        {
            if (_cameraSystemView == null)
            {
                _cameraSystemView = FindAnyObjectByType<CameraSystemView>();
            }

            if (_cameraSystemView == null)
            {
                Debug.LogWarning($"[{nameof(PlayerInitializer)}] {nameof(CameraSystemView)} が見つからないためカメラの向きをリセットできません。", this);
                return;
            }

            _cameraSystemView.ResetOrientation(forward);
        }

        /// <summary>
        ///     回避成功時の演出を再生します。
        /// </summary>
        /// <param name="damage"> 回避したダメージです。 </param>
        private void HandleDamageAvoided(Damage damage)
        {
            // 回避中に攻撃が当たったか、回避で範囲を出た直後に攻撃が来た＝ジャスト回避として、演出と短いスローを出す。
            _player?.PlayDodgeSuccessFeedback();
            _justSlowMotionViewModel?.PlayJustDodgeSlowMotion();
            // 一瞬BGMをこもらせて集中感を作る（統合レビュー 4.2）。
            ServiceLookup.GetOrNull<MusicPlayer>()?.PlayLowPassPulse(
                JUST_DODGE_LOW_PASS_SECONDS,
                JUST_DODGE_LOW_PASS_CUTOFF);
        }

        /// <summary>
        ///     プレイヤー死亡をミッションへ通知します。
        /// </summary>
        /// <param name="_"> 死亡したプレイヤーです。 </param>
        private void HandlePlayerDied(CharacterEntity _)
        {
            _missionEventController?.NotifyPlayerDead();
        }

        /// <summary>
        ///     プレイヤーのHP変化を受け取り、被弾時のみ演出用イベントを通知します。
        /// </summary>
        /// <param name="currentHealth"> 変化後の現在HPです。 </param>
        /// <param name="maxHealth"> 最大HPです。 </param>
        /// <param name="amountChanged"> HPの変化量です。ダメージは負、回復は正になります。 </param>
        private void HandlePlayerHealthChanged(float currentHealth, float maxHealth, float amountChanged)
        {
            // 回復では演出を出さないため、減少時のみ通知する。
            if (amountChanged >= 0f)
            {
                return;
            }

            // 被弾演出用に、プレイヤーの被弾を正の値へ直して通知する。
            EventBus<EOnPlayerTakeDamage>.Raise(new EOnPlayerTakeDamage(-amountChanged));
        }

        /// <summary>
        ///     プレイヤーの被弾を受け取り、リズムの入力履歴をタイムアウトと同じ扱いで破棄します。
        /// </summary>
        /// <param name="_"> 実際に減ったHPです。 </param>
        private void HandlePlayerDamageTaken(Damage _)
        {
            _musicSyncService?.ForceRhythmTimeout();
        }

        /// <summary>
        ///     回避の開始時に、無敵にして回避のマテリアル演出を再生します。
        /// </summary>
        /// <param name="duration"> 回避の継続時間です。 </param>
        /// <param name="direction"> 回避の方向です。 </param>
        private void HandleDodgeStarted(float duration, Vector3 direction)
        {
            _playerEntity.SetInvincible(true);
            _justDodgeJudge.RecordDodgeStarted();
            _player.PlayDodgeMaterialEffect(duration, direction);
            if (_justActionEffectView != null)
            {
                _justActionEffectView.BeginDodge();
            }
        }

        /// <summary>
        ///     回避の終了時に、無敵を解除して回避のマテリアル演出を戻します。
        /// </summary>
        private void HandleDodgeEnded()
        {
            _playerEntity.SetInvincible(false);
            _justDodgeJudge.RecordDodgeEnded();
            _player.ResetDodgeMaterialEffect();
            if (_justActionEffectView != null)
            {
                _justActionEffectView.EndDodge();
            }
        }

        /// <summary>
        ///     ジャスト攻撃・ジャスト回避の足元の演出をプレイヤーの子に生成し、通知へつなぎます。
        /// </summary>
        private void InitializeJustActionEffect()
        {
            _justActionEffectPresenter?.Dispose();
            _justActionEffectPresenter = null;
            if (_justActionEffectPrefab == null)
            {
                Debug.LogWarning($"[{nameof(PlayerInitializer)}] {nameof(_justActionEffectPrefab)} が未設定のため、ジャストの足元の演出を出しません。", this);
                return;
            }

            if (_justActionEffectView == null)
            {
                _justActionEffectView = Instantiate(_justActionEffectPrefab, _player.transform);
            }

            _justActionEffectPresenter = new JustActionEffectPresenter(
                _playerAttackSignal,
                _playerEntity,
                new JustActionEffectViewModel(_justActionEffectView));
        }

        /// <summary>
        ///     破棄時の購読解除を行います。
        /// </summary>
        private void OnDestroy()
        {
            _justSlowMotionPresenter?.Dispose();
            _justSlowMotionPresenter = null;
            _justActionEffectPresenter?.Dispose();
            _justActionEffectPresenter = null;
            _playerAttackSignal?.Dispose();
            _playerAttackSignal = null;
            UninitializeMobileStickFlickInput();

            if (_playerInputView != null)
            {
                _playerInputView = null;
            }

            if (_dodgeMovementApplication != null)
            {
                _dodgeMovementApplication.OnDodgeStarted -= HandleDodgeStarted;
                _dodgeMovementApplication.OnDodgeEnded -= HandleDodgeEnded;
                _dodgeMovementApplication = null;
            }

            if (_characterAnimationSignal != null && _onDodgeEndedHandler != null)
            {
                _characterAnimationSignal.OnDodgeEnded -= _onDodgeEndedHandler;
                _onDodgeEndedHandler = null;
                _characterAnimationSignal = null;
            }

            Partitura.Unregister(this);
            if (_isModuleRegistered)
            {
                Partitura.Unregister<PlayerModuleContainer>();
                _moduleContainer = null;
                _isModuleRegistered = false;
            }

            if (_playerEntity != null)
            {
                _playerEntity.OnDied -= HandlePlayerDied;
                _playerEntity.OnDamageAvoided -= HandleDamageAvoided;
                _playerEntity.OnHealthChanged -= HandlePlayerHealthChanged;
                _playerEntity.OnDamageTaken -= HandlePlayerDamageTaken;
            }
        }

        /// <summary>
        ///     登録済みContainerを解除する。
        /// </summary>
        public override void Shutdown()
        {
            _justSlowMotionPresenter?.Dispose();
            _justSlowMotionPresenter = null;
            _justActionEffectPresenter?.Dispose();
            _justActionEffectPresenter = null;
            _playerAttackSignal?.Dispose();
            _playerAttackSignal = null;
            UninitializeMobileStickFlickInput();
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
            _mobileStickFlickInputConfigKey.ReleaseLoadedAsset(this);
            _loadedMobileStickFlickInputConfig = null;
#endif
            _characterRepositoryKey.ReleaseLoadedAsset(this);
            _loadedPlayerData = null;

            if (!_isModuleRegistered)
            {
                return;
            }

            Partitura.Unregister<PlayerModuleContainer>();
            _moduleContainer = null;
            _isModuleRegistered = false;
        }

        /// <summary>
        ///     モバイル（Android・iOS）の仮想スティックフリック入力を入力Viewへ接続する。
        /// </summary>
        /// <param name="inputView"> フリック入力の通知先。 </param>
        private void InitializeMobileStickFlickInput(PlayerInputView inputView)
        {
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
            if (_mobileStickFlickInput == null)
            {
#if UNITY_ANDROID || UNITY_IOS
                Debug.LogWarning(
                    $"[{nameof(PlayerInitializer)}] {nameof(MobileStickFlickInput)} が設定されていません。",
                    this);
#endif
                return;
            }

            _mobileStickFlickInput.Initialize(inputView, _loadedMobileStickFlickInputConfig);
#endif
        }

        /// <summary>
        ///     仮想スティックフリック入力と入力Viewの接続を解除する。
        /// </summary>
        private void UninitializeMobileStickFlickInput()
        {
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
            _mobileStickFlickInput?.Uninitialize();
#endif
        }

        /// <summary>
        ///     DataID配列をSkillId配列へ変換します。
        /// </summary>
        /// <param name="dataIds"> 変換元のDataID配列です。 </param>
        /// <returns> 変換後のSkillId配列です。 </returns>
        private static SkillId[] ConvertToSkillIds(DataID[] dataIds)
        {
            if (dataIds == null || dataIds.Length == 0)
            {
                return Array.Empty<SkillId>();
            }

            List<SkillId> ids = new List<SkillId>(dataIds.Length);
            for (int i = 0; i < dataIds.Length; i++)
            {
                if (dataIds[i].Id == 0)
                {
                    continue;
                }

                ids.Add(new SkillId(dataIds[i].Id));
            }

            return ids.ToArray();
        }

        /// <summary>
        ///     Buildフェーズで必要な参照を検証します。
        /// </summary>
        /// <returns> 参照が有効な場合はtrue。 </returns>
        private bool ValidateBuildReferences()
        {
            if (_playerConfig == null
                || _playerViewPrefab == null
                || _loadedPlayerData == null
                || _characterAnimationConfig == null
                || _playerAttackAnimationConfig == null
                || _damageEffectView == null)
            {
                Debug.LogError($"[{nameof(PlayerInitializer)}] プレイヤー初期化参照が不足しています。", this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     ステージ側のスポーン地点へプレイヤーViewを生成します。
        /// </summary>
        /// <param name="spawnPointTransform"> 使用したスポーン地点です。 </param>
        /// <returns> 生成に成功した場合はtrue。 </returns>
        private bool TryInstantiatePlayerView(out Transform spawnPointTransform)
        {
            if (!TryResolvePlayerSpawnPointTransform(out spawnPointTransform))
            {
                Debug.LogError($"[{nameof(PlayerInitializer)}] {nameof(IStageSceneInstance)} または PlayerSpawnPoint が見つかりません。", this);
                return false;
            }

            _player = Instantiate(
                _playerViewPrefab,
                spawnPointTransform.position,
                spawnPointTransform.rotation);
            _player.name = _playerViewPrefab.name;
            SceneManager.MoveGameObjectToScene(_player.gameObject, gameObject.scene);

            _skillVisuals = _player.GetComponentsInChildren<SkillView>(true);
            if (!TryResolveCharacterAnimationView(out _characterAnimationView))
            {
                Destroy(_player.gameObject);
                _player = null;
                Debug.LogError($"[{nameof(PlayerInitializer)}] {nameof(CharacterAnimationView)} の取得に失敗しました。", this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     プレイヤー生成位置のTransformを解決します。
        /// </summary>
        /// <param name="spawnPointTransform"> 解決結果です。 </param>
        /// <returns> 解決に成功した場合はtrue。 </returns>
        private bool TryResolvePlayerSpawnPointTransform(out Transform spawnPointTransform)
        {
            spawnPointTransform = null;

            IStageSceneInstance stageSceneInstance = ServiceLookup.GetOrNull<IStageSceneInstance>();
            if (stageSceneInstance == null || stageSceneInstance.PlayerSpawnPointTransform == null)
            {
                return false;
            }

            spawnPointTransform = stageSceneInstance.PlayerSpawnPointTransform;
            return true;
        }

        /// <summary>
        ///     プレイヤー配下の CharacterAnimationView を解決します。
        /// </summary>
        /// <param name="characterAnimationView"> 解決したViewです。 </param>
        /// <returns> 解決に成功した場合はtrue。 </returns>
        private bool TryResolveCharacterAnimationView(out CharacterAnimationView characterAnimationView)
        {
            characterAnimationView = _player.GetComponentInChildren<CharacterAnimationView>(true);
            if (characterAnimationView != null)
            {
                return true;
            }

            Animator animator = _player.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                return false;
            }

            characterAnimationView = animator.GetComponent<CharacterAnimationView>();
            if (characterAnimationView != null)
            {
                return true;
            }

            characterAnimationView = animator.gameObject.AddComponent<CharacterAnimationView>();
            return characterAnimationView != null;
        }

        /// <summary>
        ///     裏世界で試している硬直の上書き値を読む。
        /// </summary>
        /// <returns> 読んだ設定。 </returns>
        private static GaugeGazeExperimentSettings LoadExperimentSettings()
        {
            return GaugeGazeExperimentSettingsLoader.Load();
        }
    }
}
