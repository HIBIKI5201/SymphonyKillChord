using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Sequence;
using KillChord.Runtime.Composition.InGame.Target;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using KillChord.Runtime.Domain.InGame.Stage;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.InGame.Character;
using KillChord.Runtime.View.InGame.Enemy;
using KillChord.Runtime.View.InGame.Player;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using KillChord.Runtime.Composition.InGame.Enemy.Boss;

namespace KillChord.Runtime.Composition.InGame.Enemy
{
    /// <summary>
    ///     敵インスタンスを初期化するクラス。
    ///     Buildフェーズで公開するEnemyModuleContainerはStageEffectInitializerから参照されるため、
    ///     StageEffectInitializerより先に実行される必要があります。
    /// </summary>
    [AddComponentMenu("KillChord/Composition/Enemy/EnemyInitializer")]
    public class EnemyInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(EnemyInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 700;

        /// <summary>
        ///     Addressables 経由で敵システム用アセットをロードする。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async Awaitable<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            // 選択中のバトルステージと、読み込むリポジトリのキーを確認する。
            SelectedBattleStageState selectedBattleStageState = ServiceLookup.GetOrNull<SelectedBattleStageState>();
            if (selectedBattleStageState == null
                || !selectedBattleStageState.HasSelectedBattleStage)
            {
                Debug.LogError(
                    $"[{nameof(EnemyInitializer)}] 選択済みバトルステージを取得できませんでした。",
                    this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(_enemyWaveDefinitionRepositoryKey))
            {
                Debug.LogError(
                    $"[{nameof(EnemyInitializer)}] 敵Wave定義リポジトリのキーが未設定です。",
                    this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(_enemyDefinitionRepositoryKey))
            {
                Debug.LogError(
                    $"[{nameof(EnemyInitializer)}] 個別の敵定義リポジトリのキーが未設定です。",
                    this);
                return false;
            }

            // 敵の Wave 定義と個別の敵定義のリポジトリを読み込む。
            try
            {
                _loadedEnemyWaveDefinitionRepository =
                    await _enemyWaveDefinitionRepositoryKey.LoadAssetAsync<EnemyWaveDefinitionRepository>(
                        this,
                        cancellationToken);
                _loadedEnemyDefinitionRepository =
                    await _enemyDefinitionRepositoryKey.LoadAssetAsync<EnemyDefinitionRepository>(
                        this,
                        cancellationToken);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex, this);
                return false;
            }

            if (_loadedEnemyWaveDefinitionRepository == null || _loadedEnemyDefinitionRepository == null)
            {
                return false;
            }

            // 選択中のステージの Wave と演出の一覧を作る。
            EnemyWaveDefinitionId enemyWaveDefinitionId =
                selectedBattleStageState.CurrentStageDefinition.EnemyWaveDefinitionId;
            if (!EnemyWaveSetup.TryCreateEnemyWaves(
                    _loadedEnemyWaveDefinitionRepository,
                    enemyWaveDefinitionId,
                    PlayConfiguration.EnemyWavesOverride,
                    out _loadedEnemyWaves,
                    out _loadedStageEffectCatalog))
            {
                Debug.LogError(
                    $"[{nameof(EnemyInitializer)}] 敵Wave定義IDに対応するデータが見つかりません。"
                    + $" Id: {enemyWaveDefinitionId.Value}",
                    this);
                return false;
            }

            // 敵とボスのアセットを読み込む。
            if (_enemyPools == null || !await _enemyPools.LoadAddressableAssetsAsync(cancellationToken))
            {
                Debug.LogError($"[{nameof(EnemyInitializer)}] 敵プール用アセットのロードに失敗しました。", this);
                return false;
            }

            // ウェーブにボスがいる場合は、非表示で置いたシーンのボスも探す。
            _hasWaveBoss = EnemyWaveSetup.ContainsBoss(_loadedEnemyWaves, _loadedEnemyDefinitionRepository);
            BossInitializer bossInitializer = FindBossInitializer();
            _waveBossInitializer = _hasWaveBoss ? bossInitializer : null;
            _sceneBossInitializer = _hasWaveBoss ? null : bossInitializer;
            if (_hasWaveBoss && bossInitializer == null)
            {
                Debug.LogError(
                    $"[{nameof(EnemyInitializer)}] ウェーブにボスがいますが、シーンにボスが見つかりません。",
                    this);
                return false;
            }

            if (bossInitializer != null && !await bossInitializer.ResourceLoadAsync(cancellationToken))
            {
                Debug.LogError($"[{nameof(EnemyInitializer)}] ボス用アセットのロードに失敗しました。", this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     敵関連のローカル生成物を構築して公開する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            if (!ValidateReferences())
            {
                return false;
            }

            _enemyPools.Initialize(_loadedEnemyDefinitionRepository);
            _moduleContainer = new EnemyModuleContainer(new EnemyWaveSpawnerState());
            Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
            _isModuleRegistered = true;
            _battleAIRegistry = new EnemyAIControllerRegistry();
            _moduleContainer.SetEnemyBattleAIRegistry(_battleAIRegistry);
            _invincibilityRegistry = new EnemyInvincibilityRegistry();
            _moduleContainer.SetEnemyInvincibilityRegistry(_invincibilityRegistry);
            return true;
        }

        /// <summary>
        ///     他モジュールへ結合して敵システムを初期化する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            // 依存するコンテナを取得する。
            TargetSystemModuleContainer targetSystemContainer = ServiceLookup.GetOrNull<TargetSystemModuleContainer>();
            MusicSyncModuleContainer musicSyncContainer = ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            PlayerModuleContainer playerModuleContainer = ServiceLookup.GetOrNull<PlayerModuleContainer>();

            if (targetSystemContainer == null
                || musicSyncContainer == null
                || playerModuleContainer == null)
            {
                Debug.LogError($"[{nameof(EnemyInitializer)}] 必要なContainerの取得に失敗しました。", this);
                return false;
            }

            _damageEffectView = playerModuleContainer.DamageEffectView;

            if (_damageEffectView == null)
            {
                Debug.LogError($"[{nameof(EnemyInitializer)}] ダメージエフェクトViewの取得に失敗しました。", this);
                return false;
            }

            // コンテナの参照を受け取り、敵の生成に必要なものを初期化する。
            Initialize(targetSystemContainer.TargetSystemController, _enemyPools, _moduleContainer.EnemyWaveSpawnerState);
            _musicSyncService = musicSyncContainer.MusicSyncService;
            _musicSyncState = musicSyncContainer.MusicSyncState;
            _playerEntity = playerModuleContainer.PlayerEntity;
            _playerView = playerModuleContainer.PlayerView;

            if (!_initialized)
            {
                return false;
            }

            EnemyWaveSetup.PrewarmPools(_loadedEnemyWaves, _loadedEnemyDefinitionRepository, _enemyPools);

            // 敵の生成位置はシーンに置かれているため、Composition層で集めてViewへ渡す。
            SpawnPositionPair[] spawnPositionPairs = FindObjectsByType<SpawnPositionPair>(FindObjectsSortMode.None);
            if (spawnPositionPairs.Length < 1)
            {
                Debug.LogError($"[{nameof(EnemyInitializer)}] 敵の生成位置（{nameof(SpawnPositionPair)}）がシーンに見つかりません。", this);
                return false;
            }

            _enemySpawnPositionSearcher.Initialize(_playerView.transform, spawnPositionPairs);
            _enemyInfantrySpawner.Initialize();
            _enemyArtillerySpawner.Initialize();

            // ウェーブにボスがいれば、ボスをウェーブで出現させるスポナーを作る。
            InGamePlayDirector inGamePlayDirector = FindAnyObjectByType<InGamePlayDirector>();
            if (inGamePlayDirector == null)
            {
                Debug.LogWarning(
                    $"[{nameof(EnemyInitializer)}] {nameof(InGamePlayDirector)} がシーンに見つからないため、ボスをゲームの開始・終了の制御対象に加えられません。",
                    this);
            }

            BossWaveSpawner bossWaveSpawner = null;
            if (_hasWaveBoss)
            {
                BossInitializer bossInitializer = _waveBossInitializer;
                TargetSystemController targetSystemController = targetSystemContainer.TargetSystemController;
                bossWaveSpawner = new BossWaveSpawner(
                    bossInitializer,
                    _enemySpawnPositionSearcher,
                    _moduleContainer.EnemyWaveSpawnerState,
                    () => bossInitializer.Initialize(
                        targetSystemController,
                        _enemyPools,
                        _damageNumberPoolView,
                        _damageEffectView));
                inGamePlayDirector?.AddGamePlayControllable(bossWaveSpawner);
            }

            // Wave の生成と進行を制御するものを作る。ミッションで Wave の開始を制御する場合は、自動での進行を止める。
            _moduleContainer.SetStageEffectCatalog(_loadedStageEffectCatalog);
            EnemyWaveSetup.TryResolveMissionWaveSequence(
                out MissionRuntimeService missionRuntimeService,
                out ObjectiveSequenceClearCondition objectiveSequence);
            _waveRuntime?.Dispose();
            _waveRuntime = new EnemyWaveRuntime(
                _loadedEnemyWaves,
                _loadedEnemyDefinitionRepository,
                _moduleContainer.EnemyWaveSpawnerState,
                _enemyInfantrySpawner,
                _enemyArtillerySpawner,
                bossWaveSpawner,
                _enemyWaveTimerView,
                missionRuntimeService,
                objectiveSequence);
            _moduleContainer.SetEnemyWaveSpawnerController(_waveRuntime.SpawnerController);

            // ウェーブにボスがいないときは、シーンに表示したまま置いたボスを初期化し、ゲームの開始・終了の制御対象に加える。
            if (!_hasWaveBoss)
            {
                BossInitializer sceneBossInitializer = TryInitializeBoss(targetSystemContainer.TargetSystemController, _enemyPools, _damageEffectView);
                if (sceneBossInitializer != null)
                {
                    inGamePlayDirector?.AddGamePlayControllable(sceneBossInitializer.LifeCycle);
                }
            }

            return true;
        }

        /// <summary>
        ///     初期化処理。
        /// </summary>
        /// <param name="enemyPools"></param>
        public void Initialize(TargetSystemController targetingSystem, EnemyPools enemyPools, EnemyWaveSpawnerState waveSpawnerState)
        {
            MusicSyncModuleContainer musicSyncContainer = ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            if (musicSyncContainer == null || musicSyncContainer.MusicSyncService == null)
            {
                Debug.LogError("MusicSyncInitializerが見つかりません。", this);
                return;
            }
            _musicSyncService = musicSyncContainer.MusicSyncService;

            if (musicSyncContainer.MusicSyncState == null)
            {
                Debug.LogError("MusicSyncViewが見つかりません。", this);
                return;
            }
            _musicSyncState = musicSyncContainer.MusicSyncState;
            _targetingSystem = targetingSystem;
            PlayerModuleContainer playerModuleContainer = ServiceLookup.GetOrNull<PlayerModuleContainer>();
            _playerEntity = playerModuleContainer?.PlayerEntity;
            _playerView = playerModuleContainer?.PlayerView;
            if (_playerEntity == null || _playerView == null)
            {
                Debug.LogError("Playerモジュールの取得に失敗しました。", this);
                return;
            }
            _enemyPools = enemyPools;
            _waveSpawnState = waveSpawnerState;
            _initialized = true;
        }

        /// <summary>
        ///     個別の敵定義が指定する処理種別で敵を初期化します。
        /// </summary>
        /// <param name="lifeCycle"> 初期化する敵です。 </param>
        /// <param name="enemyType"> 適用する敵の処理種別です。 </param>
        /// <param name="releaseCallback"> 敵をプールへ戻す処理です。 </param>
        public void InitializeEnemy(
            EnemyLifeCycle lifeCycle,
            EnemyType enemyType,
            Action<EnemyLifeCycle> releaseCallback)
        {
            if (!_initialized)
            {
                Debug.LogError("[EnemyInitializer] 初期化が行われていません。", this);
                return;
            }

            IEnemyAttackControllerGenerator attackControllerGenerator;
            IShellPool shellPool;
            switch (enemyType)
            {
                case EnemyType.Infantry:
                    attackControllerGenerator = new EnemyInfantryAttackControllerGenerator();
                    shellPool = null;
                    break;
                case EnemyType.Artillery:
                    attackControllerGenerator = new EnemyArtilleryAttackControllerGenerator();
                    shellPool = _enemyPools;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(enemyType), enemyType, "未対応の敵処理種別です。");
            }

            lifeCycle.Initialize(_playerView.transform, _playerEntity,
                _musicSyncState, _musicSyncService, _targetingSystem, attackControllerGenerator,
                shellPool, _damageNumberPoolView, _damageEffectView, _waveSpawnState, releaseCallback, enemyType, _battleAIRegistry,
                _invincibilityRegistry);
        }

        /// <summary>
        ///     登録済みサービスを解除する。
        /// </summary>
        public override void Shutdown()
        {
            _enemyInfantrySpawner?.Shutdown();
            _enemyArtillerySpawner?.Shutdown();
            _waveBossInitializer = null;
            _sceneBossInitializer = null;
            _waveRuntime?.Dispose();
            _waveRuntime = null;
            if (_moduleContainer != null)
            {
                _moduleContainer.ClearEnemyWaveSpawnerController();
            }

            if (_isModuleRegistered)
            {
                Partitura.Unregister<EnemyModuleContainer>();
                _isModuleRegistered = false;
            }

            _moduleContainer = null;
            _initialized = false;
            _enemyWaveDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            _enemyDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            _loadedEnemyWaveDefinitionRepository = null;
            _loadedEnemyDefinitionRepository = null;
            _loadedEnemyWaves = null;
            _loadedStageEffectCatalog = null;
        }

        [SerializeField, SourceDataAddress, Tooltip("敵Wave定義リポジトリのAddressablesキーです。")]
        private string _enemyWaveDefinitionRepositoryKey = "EnemyWaveDefinitionRepository";

        [SerializeField, SourceDataAddress, Tooltip("個別の敵定義リポジトリのAddressablesキーです。")]
        private string _enemyDefinitionRepositoryKey = "EnemyDefinitionRepository";

        [SerializeField, Tooltip("敵プールです。")]
        private EnemyPools _enemyPools;

        [SerializeField, Tooltip("敵の生成位置探索です。")]
        private EnemySpawnPositionSearcher _enemySpawnPositionSearcher;

        [SerializeField, Tooltip("歩兵スポナーです。")]
        private EnemyInfantrySpawner _enemyInfantrySpawner;

        [SerializeField, Tooltip("砲兵スポナーです。")]
        private EnemyArtillerySpawner _enemyArtillerySpawner;

        [SerializeField, Tooltip("敵ウェーブタイマーViewです。")]
        private EnemyWaveTimerView _enemyWaveTimerView;

        [SerializeField, Tooltip("ダメージ数値プールViewです。")]
        private DamageNumberPoolView _damageNumberPoolView;

        private CharacterEntity _playerEntity;
        private PlayerView _playerView;
        private MusicSyncState _musicSyncState;
        private IMusicSyncService _musicSyncService;
        private TargetSystemController _targetingSystem;
        private EnemyWaveSpawnerState _waveSpawnState;
        private bool _initialized = false;
        private bool _isModuleRegistered;
        private EnemyModuleContainer _moduleContainer;
        private EnemyAIControllerRegistry _battleAIRegistry;
        private EnemyInvincibilityRegistry _invincibilityRegistry;
        private EnemyWaveDefinitionRepository _loadedEnemyWaveDefinitionRepository;
        private EnemyDefinitionRepository _loadedEnemyDefinitionRepository;
        private EnemyWaves _loadedEnemyWaves;
        private IReadOnlyDictionary<int, IStageEffectDefinition> _loadedStageEffectCatalog;
        private EnemyWaveRuntime _waveRuntime;
        private ReusableParticleSystemView _damageEffectView;
        private bool _hasWaveBoss;
        private BossInitializer _waveBossInitializer;
        private BossInitializer _sceneBossInitializer;

        /// <summary>
        ///     シーンのボスを探します。ウェーブにボスがいる場合は、非表示のボスも対象にします。
        /// </summary>
        /// <returns> 見つかったボスの初期化ドライバ。見つからない場合はnull。 </returns>
        private BossInitializer FindBossInitializer()
        {
            FindObjectsInactive findObjectsInactive = _hasWaveBoss
                ? FindObjectsInactive.Include
                : FindObjectsInactive.Exclude;
            return FindAnyObjectByType<BossInitializer>(findObjectsInactive);
        }

        /// <summary>
        ///     Inspector参照を検証する。
        /// </summary>
        /// <returns> 参照が有効な場合はtrue。 </returns>
        private bool ValidateReferences()
        {
            if (_enemyPools == null
                || _enemySpawnPositionSearcher == null
                || _enemyInfantrySpawner == null
                || _enemyArtillerySpawner == null
                || _enemyWaveTimerView == null
                || _damageNumberPoolView == null)
            {
                Debug.LogError($"[{nameof(EnemyInitializer)}] 敵モジュール参照が不足しています。", this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     ロード時に見つけたシーンのボスを初期化する。
        /// </summary>
        /// <param name="targetingSystem"> ターゲット制御です。 </param>
        /// <param name="enemyPools"> 敵プールです。 </param>
        /// <param name="damageEffectView"> ダメージエフェクトViewです。 </param>
        /// <returns> 存在する場合はBossInitializer。 </returns>
        private BossInitializer TryInitializeBoss(TargetSystemController targetingSystem, EnemyPools enemyPools, ReusableParticleSystemView damageEffectView)
        {
            BossInitializer initializer = _sceneBossInitializer;
            if (initializer == null)
            {
                return null;
            }

            initializer.Initialize(targetingSystem, enemyPools, _damageNumberPoolView, damageEffectView);
            return initializer;
        }
    }
}
