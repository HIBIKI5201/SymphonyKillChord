using KillChord.Runtime.Adaptor.InGame.Animation;
using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Adaptor.InGame.UI;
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
using KillChord.Runtime.InfraStructure.InGame.Character;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.Utility.Persistent;
using KillChord.Runtime.View.Utility.Rendering;
using KillChord.Runtime.View;
using KillChord.Runtime.View.InGame.Character;
using KillChord.Runtime.View.InGame.Enemy;
using KillChord.Runtime.View.InGame.Enemy.AIFacade;
using KillChord.Runtime.View.InGame.Sequence;
using KillChord.Runtime.View.InGame.Target;
using KillChord.Runtime.View.InGame.UI;
using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;
using KillChord.Runtime.Composition.InGame.Animation;
using KillChord.Runtime.View.InGame.Animation;

namespace KillChord.Runtime.Composition.InGame.Enemy
{
    /// <summary>
    ///     敵の依存関係を構築する。
    /// </summary>
    [AddComponentMenu("KillChord/LifecycleFactory/Enemy/EnemyLifeCycle")]
    public class EnemyLifeCycle : MonoBehaviour, IGameplayControllable
    {
        /// <summary>
        ///     個別の敵定義が保持するゲームデータを設定します。
        /// </summary>
        /// <param name="definition"> このインスタンスへ適用する個別の敵定義です。 </param>
        /// <returns> 必要なデータがすべて設定されている場合はtrueです。 </returns>
        public bool Configure(EnemyDefinitionAsset definition)
        {
            if (definition == null)
            {
                return false;
            }

            _loadedEnemyData = definition.CharacterDefinition;
            _loadedMoveData = definition.MoveSpec;
            _loadedPostAttackBehaviorData = definition.PostAttackBehaviorSpec;
            _loadedEncounterMusicData = definition.EncounterMusicSpec;
            _loadedBattleMusicData = definition.BattleMusicSpec;
            _shellDetonateSpecs = ShellFactory.CreateMusicSpecs(definition.ShellDetonateMusicSpecs);
            _loadedMissionKeyAsset = definition.MissionKey;
            _attackIndex = definition.AttackIndex;

            return _loadedEnemyData != null
                && _loadedMoveData != null
                && _loadedEncounterMusicData != null
                && _loadedBattleMusicData != null
                && _loadedMissionKeyAsset != null
                && _characterAnimationConfig != null;
        }

        /// <summary>
        ///     初期化処理。
        /// </summary>
        /// <param name="target"></param>
        /// <param name="targetEntity"></param>
        /// <param name="musicSyncState"></param>
        /// <param name="musicSyncService"></param>
        /// <param name="targetingSystem"></param>
        /// <param name="attackControllerGenerator"></param>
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
            EnemyWaveSpawnerState waveSpawnerState,
            Action<EnemyLifeCycle> releaseCallback,
            EnemyType enemyType,
            EnemyAIControllerRegistry battleAiRegistry,
            EnemyInvincibilityRegistry invincibilityRegistry
            )
        {
            if (_view == null)
                Debug.LogError($"[{nameof(EnemyLifeCycle)}] {nameof(EnemyMoveView)}の参照がありません。");
            if (_healthView == null)
                Debug.LogError($"[{nameof(EnemyLifeCycle)}] {nameof(EnemyHealthView)}の参照がありません。");
            if (_raycastView == null)
                Debug.LogError($"[{nameof(EnemyLifeCycle)}] {nameof(EnemyRaycastDetectView)}の参照がありません。");
            if (_attackPositionSearchView == null)
                Debug.LogError($"[{nameof(EnemyLifeCycle)}] {nameof(NearestAttackPositionSearchView)}の参照がありません。");
            if (_obstacleSearchView == null)
                Debug.LogError($"[{nameof(EnemyLifeCycle)}] {nameof(NearbyObstacleSearchView)}の参照がありません。");
            if (_targetTransform == null)
            {
                Debug.LogError($"[{nameof(EnemyLifeCycle)}] _targetTransformの参照がありません", this);
                return;
            }

            _targetingSystem = targetingSystem;
            _enemyEntity = CharacterFactory.Create(_loadedEnemyData);
            _waveSpawnerState = waveSpawnerState;
            _battleAIRegistry = battleAiRegistry;
            _invincibilityRegistry = invincibilityRegistry;

            MissionModuleContainer missionModuleContainer = ServiceLookup.GetOrNull<MissionModuleContainer>();
            _missionEventController = missionModuleContainer?.MissionEventController;
            _attackControllerGenerator = attackControllerGenerator;
            _releaseCallback = releaseCallback;
            _navMeshView = new EnemyNavMeshView(_navMeshAgent);
            _deathSequenceView = new EnemyDeathSequenceView(_destroyEffectView);

            // ジャスト回避の判定とスローモーションはプレイヤーと共有する。
            Partitura.TryGet(out PlayerModuleContainer playerModuleContainer);

            // Domain生成
            EnemyMoveSpec spec = EnemyFactory.CreateEnemyMoveSpec(_loadedMoveData);
            EnemyAttackMusicSpec attackMusicSpec = EnemyFactory.CreateEnemyAttackMusicSpec(_loadedEncounterMusicData, _loadedBattleMusicData);
            EnemyPostAttackBehaviorSpec postAttackBehaviorSpec = ResolvePostAttackBehaviorSpec();
            AttackDefinition attackDefinition = _enemyEntity.CombatSpec.GetAttackDifinition(_attackIndex);

            // Adaptor
            IMusicActionScheduler musicActionScheduler = new MusicSchedulerAdaptor(musicSyncState, musicSyncService);

            EnemyWiringAssembler wiringAssembler = new EnemyWiringAssembler();
            var wiring = wiringAssembler.Build(
                _enemyEntity,
                targetEntity,
                _targetTransform,
                GetComponent<Collider>(),
                spec,
                attackMusicSpec,
                postAttackBehaviorSpec,
                attackDefinition,
                _useDiscoverySystem,
                _shellDetonateSpecs,
                musicActionScheduler,
                playerModuleContainer?.JustDodgeJudge,
                _shellSpawner,
                _attackControllerGenerator,
                _raycastView,
                _attackPositionSearchView,
                _obstacleSearchView,
                _enemyStateFacade,
                battleAiRegistry,
                _healthView);

            EnemyAIController aiController = wiring.AiController;
            EnemyBattleState battleState = wiring.BattleState;
            _attackReservationUsecase = wiring.AttackReservationUsecase;
            _aiController = aiController;
            _battleState = battleState;
            EnemyHealthHudPresenter healthHudPresenter = wiring.HealthHudPresenter;
            _healthHudPresenter = healthHudPresenter;
            _enemyHealthHudPresenter = healthHudPresenter;
            _targetable = wiring.Targetable;
            IHealthHudViewModel viewModel = wiring.ViewModel;

            _enemyHealthHudPresenter.OnDamaged += _view.PlayDamageFeedback;

            // View接続
            // プレイヤーがいない場面ではスローをかけない。
            JustSlowMotionViewModel justSlowMotionViewModel = playerModuleContainer?.JustSlowMotionViewModel;
            var animationComposition = new AnimationComposition();
            ICharacterAnimationViewContext animationContext = animationComposition.Init(
                _characterAnimationView,
                _characterAnimationConfig,
                musicSyncState,
                justSlowMotionViewModel,
                isAttackSlowMotionExcluded: true);
            _characterAnimationContext = animationContext;
            _view.Initialize(aiController, target, animationContext, musicSyncState, damageEffectView,
                () => _raycastView.IsWarningVisible || _battleState.HasActiveShellIndicators);
            _healthView.Bind(viewModel);
            // HP表示とダメージ数値は、シーンの依存として登録されたメインカメラへ向ける。
            UnityEngine.Camera mainCamera = Partitura.TryGet(out SceneDependencyModuleContainer sceneDependencyContainer)
                ? sceneDependencyContainer.MainCamera
                : null;
            _healthView.Initialize(healthHudPresenter, damageNumberPoolView, mainCamera);
            // 警告デカールへ、攻撃タイミングまでの進捗を0〜1で供給する。
            _musicSyncState = musicSyncState;
            _raycastView.Initialize(
                target,
                spec.AttackRangeMax.Value,
                _loadedMoveData.AttackHitRadius,
                GetAttackApproach);

            if (enemyType == EnemyType.Infantry)
            {
                _aiController.On1BeatBefore += _raycastView.LockWarningDirection;
                _aiController.On2BeatBefore += _raycastView.StartTrackingWarning;
                _aiController.OnAttack += _raycastView.HideWarning;
                _aiController.OnAttackCanceled += _raycastView.HideWarning;
            }
            _aiController.OnAttack += HandleEnemyAttackExecuted;
            _attackPositionSearchView.Initialize();
            if (_shellSpawner != null && shellPool != null)
            {
                _shellSpawner.Initialize(shellPool);
            }

            // ファサード初期化
            _enemyMovementAIFacade.Initialize(_view);
            _enemyBattleAIFacade.Initialize(aiController);
            _enemyStateFacade.Initialize(aiController, target, _raycastView, battleState);
            //_enemySharedFacade.Initialize(target);

            ResetDeathEffect();
        }

        /// <summary>
        ///     有効化処理。
        ///     コンポーネント有効化、インスタンスのリセット、依存や購読の再構築を行う。
        /// </summary>
        public void Activate(Vector3 position, System.Action spawnerCallback)
        {
            _isDying = false;
            _spawnerCallback = spawnerCallback;
            _enemyEntity.Reset();
            _battleState.Reset();
            _aiController.Activate();
            _healthHudPresenter.Activate();
            ResetDeathEffect();

            _enemyEntity.OnDied += HandleEnemyDied;
            _targetingSystem?.RegisterTarget(_targetable, _enemyEntity);
            _battleAIRegistry?.Register(_aiController);
            _invincibilityRegistry?.Register(_enemyEntity);

            // コンポーネント有効化
            SetDyingCollidersEnabled(true);
            _view.Activate();
            _attackPositionSearchView.enabled = true;
            EnableNavMeshAgentAt(position);
            _behaviorGraphAgent.enabled = true;
            _behaviorGraphAgent.Restart();
            gameObject.SetActive(true);
        }

        /// <summary>
        ///     マップ外側の実生成地点から、戦闘開始地点まで移動してから有効化する。
        /// </summary>
        /// <param name="entryPosition">マップ外側の実生成地点。</param>
        /// <param name="activePosition">到着後に戦闘を開始する地点。</param>
        /// <param name="spawnerCallback">無効化時にスポナーへ通知するcallback。</param>
        public async ValueTask<bool> EnterFromOutsideAsync(
            SpawnPositionPair positionPair,
            System.Action spawnerCallback,
            CancellationToken ct)
        {
            bool hasPreparedEntrance = false;
            positionPair.SetInUse(true);
            try
            {
                ct.ThrowIfCancellationRequested();

                if (!PrepareEntrance(positionPair.SpawnPosition.position))
                {
                    CancelEntrance();
                    return false;
                }

                hasPreparedEntrance = true;

                bool hasArrived =
                    await _view.MoveToTargetAysnc(
                        positionPair.EntryPosition.position,
                        ct);

                ct.ThrowIfCancellationRequested();
                if (!hasArrived || this == null)
                {
                    if (this != null)
                    {
                        CancelEntrance();
                    }
                    return false;
                }

                Activate(positionPair.EntryPosition.position, spawnerCallback);
                return true;
            }
            catch (OperationCanceledException)
            {
                if (hasPreparedEntrance && this != null)
                {
                    CancelEntrance();
                }

                throw;
            }
            catch
            {
                if (hasPreparedEntrance && this != null)
                {
                    CancelEntrance();
                }

                throw;
            }
            finally
            {
                // 例外・キャンセルで抜けた場合も使用中フラグを残すと、
                // 以降その生成位置が永久に選ばれなくなる。
                positionPair.SetInUse(false);
            }
        }

        /// <summary>
        ///     無効化処理。
        ///     コンポーネント無効化、依存解除や購読解除を行う。
        /// </summary>
        public void Deactivate()
        {
            // コンポーネント無効化
            _behaviorGraphAgent.enabled = false;
            _navMeshView.Disable();
            _attackPositionSearchView.enabled = false;
            SetDyingCollidersEnabled(true);
            _view.Deactivate();

            _enemyEntity.OnDied -= HandleEnemyDied;
            _targetingSystem?.UnregisterTarget(_targetable);
            _battleAIRegistry?.Unregister(_aiController);
            _invincibilityRegistry?.Unregister(_enemyEntity);

            _attackReservationUsecase.Deactivate();
            _aiController.Deactivate();
            _healthHudPresenter.Deactivate();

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

            _navMeshView.Resume();

            _enemyBattleAIFacade?.StartGameplay();
            _view?.StartGameplay();
        }

        /// <summary>
        ///    ゲームプレイ停止処理。
        /// </summary>
        public void StopGameplay()
        {
            _raycastView?.HideWarning();
            // 予約を破棄する前にキャンセルし、OnAttackCanceled を発火させる。
            _aiController?.CancelAttack();
            _attackReservationUsecase?.Deactivate();

            if (_behaviorGraphAgent != null)
            {
                _behaviorGraphAgent.enabled = false;
            }

            _navMeshView.Stop();

            _enemyBattleAIFacade?.StopGameplay();
            _view?.StopGameplay();
        }

        /// <summary>
        ///     予約済みの攻撃時刻までの残り時間から、警告デカール用の0〜1の接近進捗を算出します。
        /// </summary>
        /// <returns> 0〜1の進捗。予約が無い場合は0。 </returns>
        private float GetAttackApproach()
        {
            if (_musicSyncState == null
                || _attackReservationUsecase == null
                || !_attackReservationUsecase.HasReservation)
            {
                return 0f;
            }

            return _musicSyncState.GetNormalizedApproach(
                _attackReservationUsecase.AttackExecutionTime,
                WARNING_LEAD_BEAT_COUNT);
        }

        /// <summary>
        ///     攻撃後行動の仕様を解決する。敵定義のマスターデータを優先し、未設定の場合はプレハブの値を使う。
        /// </summary>
        /// <returns> 攻撃後行動の仕様です。 </returns>
        private EnemyPostAttackBehaviorSpec ResolvePostAttackBehaviorSpec()
        {
            return _loadedPostAttackBehaviorData != null
                ? _loadedPostAttackBehaviorData.ToSpec()
                : new EnemyPostAttackBehaviorSpec(
                    _postAttackStayWeight,
                    _postAttackRegroupWeight,
                    _postAttackObstacleWeight,
                    _regroupDistanceMin,
                    _regroupDistanceMax,
                    _obstacleApproachRatio,
                    _overrideArrivalThreshold);
        }

        /// <summary> 警告デカールの進捗を0から1へ変化させる区間の長さ（拍）。 </summary>
        private const double WARNING_LEAD_BEAT_COUNT = 2d;

        private MusicSyncState _musicSyncState;
        private System.Action _spawnerCallback;
        private Action<EnemyLifeCycle> _releaseCallback;
        private ICharacterAnimationViewContext _characterAnimationContext;

        [SerializeField, Tooltip("敵の移動と見た目を扱うビュー。")] private EnemyMoveView _view;
        [SerializeField, Tooltip("敵の HP 表示のビュー。")] private EnemyHealthView _healthView;
        [SerializeField, Tooltip("攻撃の射線判定と警告表示のビュー。")] private EnemyRaycastDetectView _raycastView;
        [SerializeField, Tooltip("攻撃位置を探索するビュー。")] private NearestAttackPositionSearchView _attackPositionSearchView;
        [SerializeField, Tooltip("周囲の障害物を検索するViewです。")] private NearbyObstacleSearchView _obstacleSearchView;
        [SerializeField, Tooltip("Behavior Graph から移動を操作する窓口。")] private EnemyMovementAIFacade _enemyMovementAIFacade;
        [SerializeField, Tooltip("Behavior Graph から攻撃を操作する窓口。")] private EnemyBattleAIFacade _enemyBattleAIFacade;
        [SerializeField, Tooltip("Behavior Graph から状態を参照する窓口。")] private EnemyStateFacade _enemyStateFacade;
        [SerializeField, Tooltip("Behavior Graph と共有する参照の窓口。")] private EnemySharedFacade _enemySharedFacade;
        [SerializeField, Tooltip("敵の AI を動かす Behavior Graph。")] private BehaviorGraphAgent _behaviorGraphAgent;
        [SerializeField, Tooltip("敵の経路移動に使う NavMeshAgent。")] private NavMeshAgent _navMeshAgent;
        [SerializeField, Tooltip("発見システムを使うか。オフの場合は出現時から常に発見状態で動きます。")]
        private bool _useDiscoverySystem;
        [SerializeField, Tooltip("敵のアニメーションを再生するビュー。")] private CharacterAnimationView _characterAnimationView;
        [SerializeField, Tooltip("敵キャラクターのアニメーション設定です。")]
        private CharacterAnimationCatalogConfig _characterAnimationConfig;
        [SerializeField, Tooltip("死亡時に再生するワンショットアニメーションキー。")]
        private string _deathAnimationKey = "Enemy_Death";
        [SerializeField, Tooltip("死体消滅時のワンショットアニメーションキー。")]
        private string _destroyAniamtionKey = "Enemy_Destroy";
        [SerializeField, Min(0f), Tooltip("死亡アニメーションキーが見つからない場合の待機秒数。")]
        private float _deathAnimationFallbackSeconds = 0.5f;
        [SerializeField, Tooltip("死亡アニメーション開始前に無効化する判定。未設定の場合は何もしません。")]
        private Collider[] _disableOnDyingColliders;

        [SerializeField, Tooltip("死体消滅演出。未設定の場合は何もしません。")]
        private EnemyDestroyEffectView _destroyEffectView;

        [SerializeField, Tooltip("撃破時にSE_Defeatを再生するSE用Source。")]
        private SoundEffectSource _defeatSoundSource;

        [SerializeField, Tooltip("敵ロックオン時の中心となるTransform")]
        private Transform _targetTransform;

        [Header("攻撃後行動（敵定義に攻撃後行動の仕様が無い場合に使う）")]
        [SerializeField, Min(0f), Tooltip("その場に留まり再攻撃する重み。")]
        private float _postAttackStayWeight = 0.5f;
        [SerializeField, Min(0f), Tooltip("近くの味方に合流する重み。")]
        private float _postAttackRegroupWeight = 0.25f;
        [SerializeField, Min(0f), Tooltip("近くの障害物に接近する重み。")]
        private float _postAttackObstacleWeight = 0.25f;
        [SerializeField, Min(0f), Tooltip("合流時、味方から離れる最小距離(m)。")]
        private float _regroupDistanceMin = 2f;
        [SerializeField, Min(0f), Tooltip("合流時、味方から離れる最大距離(m)。")]
        private float _regroupDistanceMax = 3f;
        [SerializeField, Range(0f, 1f), Tooltip("障害物へ近づく割合。自身と障害物の距離をこの割合だけ縮める。")]
        private float _obstacleApproachRatio = 0.3f;
        [SerializeField, Min(0f), Tooltip("上書き移動先への到達とみなす距離(m)。")]
        private float _overrideArrivalThreshold = 0.5f;

        [Header("砲兵の場合のみ必要")]
        [SerializeField, Tooltip("砲弾を生成するスポナー。")] private ShellSpawner _shellSpawner;

        private TargetSystemController _targetingSystem;
        private TransformTargetable _targetable;
        private MissionEventController _missionEventController;
        private CharacterEntity _enemyEntity;
        private IEnemyAttackControllerGenerator _attackControllerGenerator;
        private EnemyAIController _aiController;
        private EnemyAttackReservationUseCase _attackReservationUsecase;
        private EnemyNavMeshView _navMeshView;
        private EnemyDeathSequenceView _deathSequenceView;
        private IHealthHudPresenter _healthHudPresenter;
        private EnemyHealthHudPresenter _enemyHealthHudPresenter;
        private EnemyBattleState _battleState;
        private EnemyAIControllerRegistry _battleAIRegistry;
        private EnemyInvincibilityRegistry _invincibilityRegistry;
        private EnemyWaveSpawnerState _waveSpawnerState;
        private bool _isDying;
        private int _attackIndex;

        private CharacterDefinitionAsset _loadedEnemyData;
        private EnemyMoveSpecAsset _loadedMoveData;
        private EnemyPostAttackBehaviorSpecAsset _loadedPostAttackBehaviorData;
        private EnemyMusicSpecAsset _loadedEncounterMusicData;
        private EnemyMusicSpecAsset _loadedBattleMusicData;
        private MusicSyncSpec[] _shellDetonateSpecs = Array.Empty<MusicSyncSpec>();
        private EnemyMissionKeyAsset _loadedMissionKeyAsset;

        /// <summary>
        ///     入場移動に必要な表示とNavMeshAgentのみ有効化する。
        /// </summary>
        /// <param name="position">入場開始地点。</param>
        /// <returns>入場開始地点へ配置できた場合はtrue。</returns>
        private bool PrepareEntrance(Vector3 position)
        {
            if (_behaviorGraphAgent != null)
            {
                _behaviorGraphAgent.enabled = false;
            }

            if (_attackPositionSearchView != null)
            {
                _attackPositionSearchView.enabled = false;
            }

            gameObject.SetActive(true);

            if (!EnableNavMeshAgentAt(position))
            {
                return false;
            }

            _navMeshView.Resume();
            return true;
        }

        /// <summary>
        ///     NavMeshAgentを指定位置へ配置した上で有効化する。
        /// </summary>
        /// <param name="position">配置先のNavMesh上の位置。</param>
        /// <returns>NavMesh上へ配置できた場合はtrue。</returns>
        private bool EnableNavMeshAgentAt(Vector3 position)
        {
            bool isPlaced = _navMeshView.EnableAt(transform, position);
            if (!isPlaced)
            {
                Debug.LogWarning(
                    $"[{nameof(EnemyLifeCycle)}] NavMesh上に配置できなかったため入場を中止します。 位置: {position}", this);
            }

            return isPlaced;
        }

        /// <summary>
        ///     死亡演出を挟んでから完全な無効化処理を行う。
        /// </summary>
        private async UniTask DieAsync()
        {
            if (_isDying)
            {
                return;
            }

            _isDying = true;
            BeginDying();
            try
            {
                await _deathSequenceView.PlayAsync(
                    _characterAnimationContext,
                    _deathAnimationKey,
                    _destroyAniamtionKey,
                    _deathAnimationFallbackSeconds,
                    destroyCancellationToken);
                Deactivate();
                // Waveの切り替えは、死亡演出が終わってから行う。
                _waveSpawnerState.NotifyEnemyRemoved();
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
        ///     死亡アニメーション前に、戦闘処理や判定を停止する。
        /// </summary>
        private void BeginDying()
        {
            // 死亡イベントの購読を解除し、攻撃と AI を止める。
            if (_enemyEntity != null)
            {
                _enemyEntity.OnDied -= HandleEnemyDied;
            }

            // 予約を破棄する前にキャンセルし、OnAttackCanceled を発火させる。
            _aiController?.CancelAttack();
            _attackReservationUsecase?.Deactivate();
            // 発射済みで着弾前の砲弾も消す。
            _battleState?.CancelShells();
            _raycastView?.HideWarning();
            _aiController?.Deactivate();
            _enemyBattleAIFacade?.StopGameplay();
            _view?.StopGameplay();

            // 行動と移動を止める。
            if (_behaviorGraphAgent != null)
            {
                _behaviorGraphAgent.enabled = false;
            }

            _navMeshView.Stop();

            if (_attackPositionSearchView != null)
            {
                _attackPositionSearchView.enabled = false;
            }

            // ターゲットと AI の登録を解除し、当たり判定を無効にする。
            _targetingSystem?.UnregisterTarget(_targetable);
            _battleAIRegistry?.Unregister(_aiController);
            _invincibilityRegistry?.Unregister(_enemyEntity);
            SetDyingCollidersEnabled(false);
        }

        /// <summary>
        ///     プールから再利用した際に、前回の死亡演出の変化を既定値へ戻す。
        /// </summary>
        private void ResetDeathEffect()
        {
            if (_destroyEffectView == null)
            {
                return;
            }

            _destroyEffectView.ResetDeathEffect();
        }

        /// <summary>
        ///     入場移動を中断して敵をプールへ戻す。
        /// </summary>
        private void CancelEntrance()
        {
            _view?.StopGameplay();

            if (_behaviorGraphAgent != null)
            {
                _behaviorGraphAgent.enabled = false;
            }

            if (_attackPositionSearchView != null)
            {
                _attackPositionSearchView.enabled = false;
            }

            _navMeshView.StopAndDisable();

            gameObject.SetActive(false);
            _releaseCallback?.Invoke(this);
        }

        /// <summary>
        ///     死亡時に止める判定の有効状態を切り替える。
        /// </summary>
        /// <param name="enabled">有効にする場合はtrue。</param>
        private void SetDyingCollidersEnabled(bool enabled)
        {
            if (_disableOnDyingColliders == null)
            {
                return;
            }

            for (int i = 0; i < _disableOnDyingColliders.Length; i++)
            {
                if (_disableOnDyingColliders[i] == null)
                {
                    continue;
                }

                _disableOnDyingColliders[i].enabled = enabled;
            }
        }

        /// <summary>
        ///     敵死亡時に実行する処理。
        /// </summary>
        /// <param name="diedEnemy"> 死亡した敵のEntity。</param>
        private void HandleEnemyDied(CharacterEntity diedEnemy)
        {
            // すでに死亡処理中の場合は、通知とSEの二重発火を防ぐ。
            if (_isDying)
            {
                return;
            }

            // 撃破演出用に、敵の撃破を通知する。
            EventBus<EOnEnemyDefeated>.Raise(new EOnEnemyDefeated(diedEnemy.Id));
            _defeatSoundSource?.Play();

            // ミッションへの撃破通知は、死亡演出の完了を待たずに体力が尽きた瞬間に行う。
            if (_missionEventController != null && _loadedMissionKeyAsset != null)
            {
                _missionEventController.NotifyEnemyKilled(_loadedMissionKeyAsset.Id);
            }

            // Waveの全滅判定も、キル数と同じく体力が尽きた瞬間に行う。
            _waveSpawnerState.NotifyEnemyDefeated();

            _ = DieAsync();
        }

        /// <summary>
        ///     敵が攻撃を実行したことをMissionへ通知します。
        /// </summary>
        private void HandleEnemyAttackExecuted()
        {
            _missionEventController?.NotifyActionPerformed(MissionActionKind.EnemyAttack);
        }

        /// <summary>
        ///     攻撃の予約を取り消し、ロード済みアセットを解放します。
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

            // 攻撃前に破棄された場合に、残った予約が破棄済みの敵を動かさないようにする。
            _attackReservationUsecase?.Dispose();
            _healthHudPresenter?.Dispose();
            _targetingSystem?.UnregisterTarget(_targetable);
            _battleAIRegistry?.Unregister(_aiController);
            _invincibilityRegistry?.Unregister(_enemyEntity);
            _targetable?.Dispose();
            _loadedEnemyData = null;
            _loadedMoveData = null;
            _loadedPostAttackBehaviorData = null;
            _loadedEncounterMusicData = null;
            _loadedBattleMusicData = null;
            _loadedMissionKeyAsset = null;
        }
    }
}

