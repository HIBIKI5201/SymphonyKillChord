using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Adaptor.InGame.UI;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Character;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.Utility.Persistent;
using KillChord.Runtime.View.InGame.Character;
using KillChord.Runtime.View.InGame.Enemy;
using KillChord.Runtime.View.InGame.Sequence;
using KillChord.Runtime.View.InGame.Target;
using KillChord.Runtime.View.InGame.UI;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;
using KillChord.Runtime.Adaptor.InGame.Enemy.Boss;
using KillChord.Runtime.Application.InGame.Enemy.Boss;
using KillChord.Runtime.Domain.InGame.Enemy.Boss;
using KillChord.Runtime.InfraStructure.InGame.Enemy.Boss;

namespace KillChord.Runtime.Composition.InGame.Enemy.Boss
{
    /// <summary>
    ///     ボスの依存関係を構築する。
    ///     View / Facade / AIController は Boss 専用型を使う。
    ///     複数攻撃パターンを保持し、攻撃ごとに専用 BattleState + Controller を持つ。
    /// </summary>
    [AddComponentMenu("KillChord/LifecycleFactory/Enemy/BossLifeCycle")]
    public class BossLifeCycle : MonoBehaviour, IGameplayControllable
    {
        /// <summary> ボスが撃破されたときに呼ばれます。 </summary>
        public event System.Action OnDefeated;

        /// <summary>
        ///     ボス用 Addressables アセットをロードします。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public async Task<bool> LoadAddressableAssetsAsync(CancellationToken cancellationToken)
        {
            try
            {
                CharacterDefinitionRepository characterRepository =
                    await _characterRepositoryKey.LoadAssetAsync<CharacterDefinitionRepository>(this, cancellationToken);
                characterRepository?.TryGetAsset(new CharacterDefinitionId(_characterId.Id), out _loadedEnemyData);
                _loadedMoveData = await _moveDataKey.LoadAssetAsync<EnemyMoveSpecAsset>(this, cancellationToken);
                EnemyMissionKeyRepository missionKeyRepository =
                    await _missionKeyRepositoryKey.LoadAssetAsync<EnemyMissionKeyRepository>(this, cancellationToken);
                missionKeyRepository?.TryGetAsset(new EnemyMissionKey(_missionKeyId.Id), out _loadedMissionKeyAsset);
                _loadedAttackEntryRepo = await _attackEntryRepoKey.LoadAssetAsync<BossAttackEntryRepository>(this, cancellationToken);
            }
            catch (Exception ex) { Debug.LogException(ex, this); }

            return _loadedEnemyData != null
                && _loadedMoveData != null
                && _loadedMissionKeyAsset != null
                && _loadedAttackEntryRepo != null;
        }

        /// <summary>
        ///     初期化処理。
        /// </summary>
        /// <remarks>
        ///     attackControllerGenerator は通常敵との互換のため受け取るが、
        ///     ボスは攻撃種別ごとに内部で専用 Generator を使うため未使用。
        /// </remarks>
        public void Initialize(
            Transform target,
            CharacterEntity targetEntity,
            MusicSyncState musicSyncState,
            IMusicSyncService musicSyncService,
            TargetSystemController targetingSystem,
            IEnemyAttackControllerGenerator attackControllerGenerator,
            IShellPool shellPool,
            DamageNumberPoolView damageNumberPoolView,
            ReusableParticleSystemView damageEffectView,
            Action<BossLifeCycle> releaseCallback
            )
        {
            if (_view == null)
            {
                Debug.LogError($"[{nameof(BossLifeCycle)}] {nameof(BossMoveView)}の参照がありません。");
                return;
            }

            if (_healthView == null)
            {
                Debug.LogError($"[{nameof(BossLifeCycle)}] {nameof(EnemyHealthView)}の参照がありません。");
                return;
            }

            if (_raycastView == null)
            {
                Debug.LogError($"[{nameof(BossLifeCycle)}] {nameof(EnemyRaycastDetectView)}の参照がありません。");
                return;
            }

            if (_attackPositionSearchView == null)
            {
                Debug.LogError($"[{nameof(BossLifeCycle)}] {nameof(NearestAttackPositionSearchView)}の参照がありません。");
                return;
            }

            if (_loadedAttackEntryRepo?.AttackEntries == null || _loadedAttackEntryRepo.AttackEntries.Length == 0)
            {
                Debug.LogError($"[{nameof(BossLifeCycle)}] 攻撃エントリ(_attackEntryRepo)が設定されていません。");
                return;
            }
            if (_targetTransform == null)
            {
                Debug.LogError($"[{nameof(BossLifeCycle)}] _targetTransformの参照がありません", this);
                return;
            }

            _targetingSystem = targetingSystem;
            _enemyEntity = CharacterFactory.Create(_loadedEnemyData);

            MissionModuleContainer missionModuleContainer = ServiceLookup.GetOrNull<MissionModuleContainer>();
            _missionEventController = missionModuleContainer?.MissionEventController;
            _releaseCallback = releaseCallback;

            // 敵射線判定
            EnemyRaycastDetectController raycastController = new EnemyRaycastDetectController(_raycastView);
            EnemyRaycastDetectController tripleShotRaycastController = new EnemyRaycastDetectController(_tripleShotRaycastView);
            EnemyRaycastDetectService raycastDetectService = new EnemyRaycastDetectService(raycastController);
            EnemyRaycastDetectService tripleRaycastDetectService = new EnemyRaycastDetectService(tripleShotRaycastController);

            // 攻撃位置探索
            NearestAttackPositionSearchController attackPositionSearchController = new NearestAttackPositionSearchController(_attackPositionSearchView);
            NearestAttackPositionSearchService attackPositionSearchService = new NearestAttackPositionSearchService(attackPositionSearchController);

            // Domain生成
            EnemyMoveSpec spec = EnemyFactory.CreateEnemyMoveSpec(_loadedMoveData);

            // Adaptor
            IMusicActionScheduler musicActionScheduler = new MusicSchedulerAdaptor(musicSyncState, musicSyncService);

            // UseCase
            // ジャスト回避の判定はプレイヤーと共有する。
            JustDodgeJudge justDodgeJudge = Partitura.TryGet(out PlayerModuleContainer playerModuleContainer)
                ? playerModuleContainer.JustDodgeJudge
                : null;
            EnemyMoveUseCase moveUsecase = new EnemyMoveUseCase(spec, raycastDetectService, attackPositionSearchService);
            EnemyAttackUseCase attackUsecase = new EnemyAttackUseCase(raycastDetectService, justDodgeJudge);
            EnemyTripleShotAttackUseCase tripleShotAttackUsecase = new EnemyTripleShotAttackUseCase(tripleRaycastDetectService, justDodgeJudge);
            AttackReservationUseCase reservationUsecase = new AttackReservationUseCase(musicActionScheduler);
            _reservationUsecase = reservationUsecase;

            // AI判定用（移動・硬直・範囲）の戦闘状態。先頭攻撃の定義で初期化する。
            AttackDefinition firstDefinition = _enemyEntity.CombatSpec.GetAttackDifinition(_loadedAttackEntryRepo.AttackEntries[0].AttackIndex);
            EnemyBattleState aiBattleState = new EnemyBattleState(_enemyEntity, targetEntity, firstDefinition);
            _aiBattleState = aiBattleState;

            // 攻撃種別ごとの Generator。
            var generators = new Dictionary<BossAttackKind, IEnemyAttackControllerGenerator>
            {
                { BossAttackKind.Infantry,   new EnemyInfantryAttackControllerGenerator() },
                { BossAttackKind.Artillery,  new EnemyArtilleryAttackControllerGenerator() },
                { BossAttackKind.TripleShot, new EnemyTripleShotAttackControllerGenerator() },
            };

            // 攻撃パターンを構築。各パターンは定義固定の専用 BattleState を持つ。
            var patterns = new List<BossAttackPattern>(_loadedAttackEntryRepo.AttackEntries.Length);
            _patternBattleStates.Clear();
            Dictionary<Type, IRaycastDetectView> raycastViews = new();
            foreach (BossAttackEntryAsset entry in _loadedAttackEntryRepo.AttackEntries)
            {
                AttackDefinition definition = _enemyEntity.CombatSpec.GetAttackDifinition(entry.AttackIndex);
                MusicSyncSpec musicSpec = new MusicSyncSpec(
                    entry.MusicData.BarFlag,
                    entry.MusicData.TimeSignature,
                    entry.MusicData.TargetBeat);

                EnemyBattleState patternState = new EnemyBattleState(
                    _enemyEntity,
                    targetEntity,
                    definition,
                    false,
                    ShellFactory.CreateMusicSpecs(entry.ShellDetonateMusicSpecs));
                _patternBattleStates.Add(patternState);
                EnemyAttackControllerContext ctx = new EnemyAttackControllerContext(attackUsecase, tripleShotAttackUsecase, patternState, _shellSpawner);
                IEnemyAttackController controller = generators[entry.Kind].Generate(ctx);

                // 通常銃撃と3方向攻撃のRaycastViewを保持する
                if (controller is EnemyInfantryAttackController)
                {
                    raycastViews[typeof(EnemyInfantryAttackController)] = _raycastView;
                }
                if (controller is EnemyTripleShotAttackController)
                {
                    raycastViews[typeof(EnemyTripleShotAttackController)] = _tripleShotRaycastView;
                }

                patterns.Add(new BossAttackPattern(definition, musicSpec, controller));
            }

            // Controller
            BossAIController aiController = new BossAIController(_enemyEntity, moveUsecase, reservationUsecase, aiBattleState, _bossStateFacade, raycastViews, patterns);
            _aiController = aiController;

            IHealthHudViewModel viewModel = new HealthHudViewModel(_enemyEntity.CurrentHealth.Value, _enemyEntity.MaxHealth.Value);
            // HP Presenter
            var healthHudPresenter = new EnemyHealthHudPresenter(_enemyEntity, _enemyEntity.Id, viewModel, _healthView);
            _healthHudPresenter = healthHudPresenter;
            _enemyHealthHudPresenter = healthHudPresenter;

            _enemyHealthHudPresenter.OnDamaged += _view.PlayDamageFeedback;

            CharacterEntity enemyEntity = _enemyEntity;
            _targetable = new TransformTargetable(
                _enemyEntity.Id,
                _targetTransform,
                GetComponent<Collider>(),
                () => enemyEntity.CurrentHealth.Value);

            // View接続
            _view.Initialize(aiController, target, damageEffectView);
            _healthView.Bind(viewModel);
            // HP表示とダメージ数値は、シーンの依存として登録されたメインカメラへ向ける。
            UnityEngine.Camera mainCamera = Partitura.TryGet(out SceneDependencyModuleContainer sceneDependencyContainer)
                ? sceneDependencyContainer.MainCamera
                : null;
            _healthView.Initialize(healthHudPresenter, damageNumberPoolView, mainCamera);
            _raycastView.Initialize(target, spec.AttackRangeMax.Value, _loadedMoveData.AttackHitRadius);
            _tripleShotRaycastView.Initialize(target, spec.AttackRangeMax.Value);
            _attackPositionSearchView.Initialize();
            if (_shellSpawner != null && shellPool != null)
            {
                _shellSpawner.Initialize(shellPool);
            }

            // ファサード初期化（Boss専用）
            _bossMovementAIFacade.Initialize(_view);
            _bossBattleAIFacade.Initialize(aiController);
            _bossStateFacade.Initialize(aiController, target, _raycastView);
            _bossSharedFacade.Initialize(target);
        }

        /// <summary>
        ///     有効化処理。
        /// </summary>
        public void Activate(Vector3 position, System.Action spawnerCallback)
        {
            _spawnerCallback = spawnerCallback;
            _enemyEntity.Reset();
            _aiBattleState.Reset();
            _aiController.Activate();
            _healthHudPresenter.Activate();

            _enemyEntity.OnDied += HandleEnemyDied;
            _targetingSystem?.RegisterTarget(_targetable, _enemyEntity);

            // コンポーネント有効化
            _view.Activate();
            _attackPositionSearchView.enabled = true;
            _navMeshAgent.enabled = true;
            _navMeshAgent.Warp(position);
            _behaviorGraphAgent.enabled = true;
            _behaviorGraphAgent.Restart();
            gameObject.SetActive(true);
        }

        /// <summary>
        ///     無効化処理。
        /// </summary>
        public void Deactivate()
        {
            // コンポーネント無効化
            _behaviorGraphAgent.enabled = false;
            _navMeshAgent.enabled = false;
            _attackPositionSearchView.enabled = false;
            _view.Deactivate();

            _enemyEntity.OnDied -= HandleEnemyDied;
            _targetingSystem?.UnregisterTarget(_targetable);

            _reservationUsecase.Deactivate();
            _aiController.Deactivate();
            _healthHudPresenter.Deactivate();

            // 発射済みで着弾前の砲弾も消す。
            foreach (EnemyBattleState patternState in _patternBattleStates)
            {
                patternState.CancelShells();
            }

            _spawnerCallback?.Invoke();
            _spawnerCallback = null;
            gameObject.SetActive(false);
            _releaseCallback?.Invoke(this);
        }

        /// <summary>
        ///    ゲームプレイ開始処理。
        /// </summary>
        public void StartGameplay()
        {
            if (_behaviorGraphAgent != null)
            {
                _behaviorGraphAgent.enabled = true;
                _behaviorGraphAgent.Restart();
            }

            if (_navMeshAgent != null && _navMeshAgent.enabled)
            {
                _navMeshAgent.isStopped = false;
            }

            _bossBattleAIFacade?.StartGameplay();
            _view?.StartGameplay();
            Activate(transform.position, null);
        }

        /// <summary>
        ///    ゲームプレイ停止処理。
        /// </summary>
        public void StopGameplay()
        {
            // 予約を破棄する前にキャンセルする。
            _aiController?.CancelAttack();
            _reservationUsecase?.Deactivate();

            if (_behaviorGraphAgent != null)
            {
                _behaviorGraphAgent.enabled = false;
            }

            if (_navMeshAgent != null && _navMeshAgent.enabled && _navMeshAgent.isOnNavMesh)
            {
                _navMeshAgent.isStopped = true;
                _navMeshAgent.ResetPath();
                _navMeshAgent.velocity = Vector3.zero;
                _navMeshAgent.updateRotation = false;
            }

            _bossBattleAIFacade?.StopGameplay();
            _view?.StopGameplay();
            Deactivate();
        }

        private System.Action _spawnerCallback;
        private Action<BossLifeCycle> _releaseCallback;

        [SerializeField, SourceDataAddress, Tooltip("キャラクター定義リポジトリの Addressables キーです。")] private string _characterRepositoryKey;
        [SerializeField, SourceDataCollection("Character"), Tooltip("このボスが対応するキャラクター定義のIDです。")] private DataID _characterId;
        [SerializeField, SourceDataAddress, Tooltip("ボス移動仕様の Addressables キーです。")] private string _moveDataKey;

        [SerializeField, Tooltip("ボスの移動と見た目を扱うビュー。")] private BossMoveView _view;
        [SerializeField, Tooltip("ボスの HP 表示のビュー。")] private EnemyHealthView _healthView;
        [SerializeField, Tooltip("攻撃の射線判定と警告表示のビュー。")] private EnemyRaycastDetectView _raycastView;
        [SerializeField, Tooltip("3連射攻撃の射線判定と警告表示のビュー。")] private TripleShotRaycastDetectView _tripleShotRaycastView;
        [SerializeField, Tooltip("攻撃位置を探索するビュー。")] private NearestAttackPositionSearchView _attackPositionSearchView;
        [SerializeField, SourceDataAddress, Tooltip("ボスミッションキーリポジトリの Addressables キーです。")] private string _missionKeyRepositoryKey;
        [SerializeField, SourceDataCollection("EnemyMissionKey"), Tooltip("このボスが対応する敵ミッションキーのIDです。")] private DataID _missionKeyId;
        [SerializeField, SourceDataAddress, Tooltip("ボス攻撃定義群の Addressables キーです。")] private string _attackEntryRepoKey;
        [SerializeField, Tooltip("Behavior Graph から移動を操作する窓口。")] private BossMovementAIFacade _bossMovementAIFacade;
        [SerializeField, Tooltip("Behavior Graph から攻撃を操作する窓口。")] private BossBattleAIFacade _bossBattleAIFacade;
        [SerializeField, Tooltip("Behavior Graph から状態を参照する窓口。")] private BossStateFacade _bossStateFacade;
        [SerializeField, Tooltip("Behavior Graph と共有する参照の窓口。")] private BossSharedFacade _bossSharedFacade;
        [SerializeField, Tooltip("ボスの AI を動かす Behavior Graph。")] private BehaviorGraphAgent _behaviorGraphAgent;
        [SerializeField, Tooltip("ボスの経路移動に使う NavMeshAgent。")] private NavMeshAgent _navMeshAgent;

        [SerializeField, Tooltip("敵ロックオン時の中心となるTransform")]
        private Transform _targetTransform;

        [Header("砲撃攻撃を含む場合に必要")]
        [SerializeField, Tooltip("砲弾を生成するスポナー。")] private ShellSpawner _shellSpawner;

        private TargetSystemController _targetingSystem;
        private TransformTargetable _targetable;
        private MissionEventController _missionEventController;
        private CharacterEntity _enemyEntity;
        private BossAIController _aiController;
        private AttackReservationUseCase _reservationUsecase;
        private IHealthHudPresenter _healthHudPresenter;
        private EnemyBattleState _aiBattleState;
        private readonly List<EnemyBattleState> _patternBattleStates = new();
        private CharacterDefinitionAsset _loadedEnemyData;
        private EnemyMoveSpecAsset _loadedMoveData;
        private EnemyMissionKeyAsset _loadedMissionKeyAsset;
        private BossAttackEntryRepository _loadedAttackEntryRepo;
        private EnemyHealthHudPresenter _enemyHealthHudPresenter;

        /// <summary>
        ///     ボス死亡時に実行する処理。
        /// </summary>
        /// <param name="diedEnemy"> 死亡したボスのEntity。</param>
        private void HandleEnemyDied(CharacterEntity diedEnemy)
        {
            // 撃破演出用に、ボスの撃破を通知する。
            EventBus<EOnEnemyDefeated>.Raise(new EOnEnemyDefeated(diedEnemy.Id));

            if (_missionEventController != null && _loadedMissionKeyAsset != null)
            {
                _missionEventController.NotifyEnemyKilled(_loadedMissionKeyAsset.Id);
            }

            OnDefeated?.Invoke();
            Deactivate();
        }

        /// <summary>
        ///     ロード済みアセットを解放します。
        /// </summary>
        private void OnDestroy()
        {
            if (_enemyEntity != null)
            {
                _enemyEntity.OnDied -= HandleEnemyDied;
            }

            if (_enemyHealthHudPresenter != null)
            {
                _enemyHealthHudPresenter.OnDamaged -= _view.PlayDamageFeedback;
            }

            _healthHudPresenter?.Deactivate();
            _targetingSystem?.UnregisterTarget(_targetable);
            _targetable?.Dispose();
            _characterRepositoryKey.ReleaseLoadedAsset(this);
            _moveDataKey.ReleaseLoadedAsset(this);
            _missionKeyRepositoryKey.ReleaseLoadedAsset(this);
            _attackEntryRepoKey.ReleaseLoadedAsset(this);
            _loadedEnemyData = null;
            _loadedMoveData = null;
            _loadedMissionKeyAsset = null;
            _loadedAttackEntryRepo = null;
        }
    }
}

