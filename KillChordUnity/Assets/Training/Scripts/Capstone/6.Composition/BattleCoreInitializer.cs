using System.Threading;
using Cysharp.Threading.Tasks;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;
using KillChord.Training.Capstone.Infrastructure;
using SymphonyFramework.PartituraModule;
using UnityEngine;

namespace KillChord.Training.Capstone.Composition
{
    /// <summary>
    ///     戦闘の処理（Domain・Application・Infrastructure）を組み立て、Partitura へ登録する。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(BattleCoreInitializer))]
    public sealed class BattleCoreInitializer : BattleInitializerBase
    {
        /// <inheritdoc />
        public override int Order => ORDER;

        /// <inheritdoc />
        public override UniTask<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            if (_unitCatalog == null || _characterMasters.Length == 0)
            {
                Debug.LogError($"[{nameof(BattleCoreInitializer)}] マスタデータが設定されていません。", this);
                return UniTask.FromResult(false);
            }

            // Infrastructure 層。
            IUnitMasterRepository unitRepository = new MasterUnitRepository(_unitCatalog);
            ICharacterMasterRepository characterRepository = new MasterCharacterRepository(_characterMasters);
            IRandomGateway random = new UnityRandomGateway();
            IBattleTimeGateway time = new UnityTimeGateway();

            // Domain 層と Application 層。
            BattleEntity battle = new BattleFactory().Create();
            CharacterFactory characterFactory = new(characterRepository);
            _container = new BattleModuleContainer(
                new BattleQueryService(battle, unitRepository),
                new BattleTickSystem(battle, new AttackUseCase(random), time),
                new StartBattleUseCase(battle),
                new SpawnUnitUseCase(battle, unitRepository, characterFactory, random),
                new UpdateCharacterPositionUseCase(battle));

            return UniTask.FromResult(Partitura.Register(_container));
        }

        /// <inheritdoc />
        public override void Shutdown()
        {
            if (_container == null)
            {
                return;
            }

            Partitura.Unregister(_container);
            _container = null;
        }

        private const int ORDER = 0;

        [SerializeField, Tooltip("ユニットの一覧。")]
        private UnitCatalogAsset _unitCatalog;

        [SerializeField, Tooltip("ミニオンのマスタデータ。種類ごとに1つ入れる。")]
        private CharacterMasterAsset[] _characterMasters;

        private BattleModuleContainer _container;
    }
}
