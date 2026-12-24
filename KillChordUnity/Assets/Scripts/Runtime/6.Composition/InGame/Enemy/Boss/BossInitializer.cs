using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.View.InGame.Character;
using KillChord.Runtime.View.InGame.Enemy;
using KillChord.Runtime.View.InGame.Player;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Enemy.Boss
{
    /// <summary>
    ///     ボスの初期化モジュール。
    ///     依存（音楽同期・プレイヤー・ターゲット管理）を集めて
    ///     BossLifeCycle を初期化できるようにし、BossModuleContainer として公開する。
    ///     <para>
    ///         本編のボス戦で使う。EnemyInitializer と BossWaveSpawner が BossModuleContainer を取得して
    ///         ボスを初期化・出現させるため、Boss.prefab から外さない。
    ///     </para>
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Enemy/BossInitializer")]
    public class BossInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(BossInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 710;

        /// <summary> 非アクティブ状態でシーンに配置されていても初期化対象に含めるかどうかです。 </summary>
        public override bool IsIncludedWhenInactive => true;

        /// <summary>
        ///     BossLifeCycle取得用のプロパティ。
        /// </summary>
        public BossLifeCycle LifeCycle => _boss;

        /// <summary>
        ///     ボス用 Addressables アセットを先行ロードします。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            if (_boss == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] BossLifeCycleが見つかりません。", this);
                return false;
            }

            return await _boss.LoadAddressableAssetsAsync(cancellationToken);
        }

        /// <summary>
        ///     ボスモジュールの公開物を構築して登録する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            if (_boss == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] BossLifeCycleが見つかりません。", this);
                return false;
            }

            _moduleContainer = new BossModuleContainer(gameObject, _boss, gameObject.activeInHierarchy, InitializeBossInternal);
            Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
            _isModuleRegistered = true;
            return true;
        }

        /// <summary>
        ///     登録済みサービスを解除する。
        /// </summary>
        public override void Shutdown()
        {
            if (_isModuleRegistered)
            {
                Partitura.Unregister<BossModuleContainer>();
                _isModuleRegistered = false;
            }

            _moduleContainer = null;
        }

        [SerializeField, Tooltip("初期化するボス。")]
        private BossLifeCycle _boss;

        private CharacterEntity _playerEntity;
        private PlayerView _playerView;
        private MusicSyncState _musicSyncState;
        private IMusicSyncService _musicSyncService;
        private TargetSystemController _targetingSystem;
        private EnemyPools _enemyPools;
        private bool _isModuleRegistered;
        private BossModuleContainer _moduleContainer;

        /// <summary>
        ///     ボスを初期化する。
        /// </summary>
        private bool InitializeBossInternal(
            TargetSystemController targetingSystem,
            EnemyPools enemyPools,
            DamageNumberPoolView damageNumberPoolView,
            ReusableParticleSystemView damageEffectView)
        {
            if (_boss == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] BossLifeCycleが見つかりません。", this);
                return false;
            }

            if (damageNumberPoolView == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] DamageNumberPoolViewが見つかりません。", this);
                return false;
            }

            if (damageEffectView == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] DamageEffectViewが見つかりません。", this);
                return false;
            }

            MusicSyncModuleContainer musicSyncModuleContainer = ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            if (musicSyncModuleContainer == null || musicSyncModuleContainer.MusicSyncService == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] MusicSyncInitializerが見つかりません。", this);
                return false;
            }

            if (musicSyncModuleContainer.MusicSyncState == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] MusicSyncViewが見つかりません。", this);
                return false;
            }
            _musicSyncService = musicSyncModuleContainer.MusicSyncService;
            _musicSyncState = musicSyncModuleContainer.MusicSyncState;
            _targetingSystem = targetingSystem;
            PlayerModuleContainer playerModuleContainer = ServiceLookup.GetOrNull<PlayerModuleContainer>();
            _playerEntity = playerModuleContainer?.PlayerEntity;
            _playerView = playerModuleContainer?.PlayerView;
            if (_playerEntity == null || _playerView == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] Playerモジュールの取得に失敗しました。", this);
                return false;
            }
            if (enemyPools == null)
            {
                Debug.LogError($"[{nameof(BossInitializer)}] EnemyPoolsの取得に失敗しました。", this);
                return false;
            }
            _enemyPools = enemyPools;
            // ボス初期化。attackControllerGenerator はボスでは未使用のため null。
            _boss.Initialize(
                _playerView.transform,
                _playerEntity,
                _musicSyncState,
                _musicSyncService,
                _targetingSystem,
                null,
                _enemyPools,
                damageNumberPoolView,
                damageEffectView,
                null);
            return true;
        }
    }
}
