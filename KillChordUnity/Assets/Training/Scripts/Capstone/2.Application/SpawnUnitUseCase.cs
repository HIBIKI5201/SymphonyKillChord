using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     兵力を使って、プレイヤーのユニットを戦場に出す。
    /// </summary>
    public sealed class SpawnUnitUseCase
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="battle"> 戦闘の状態。 </param>
        /// <param name="unitRepository"> ユニットのマスタデータ。 </param>
        /// <param name="characterFactory"> ミニオンを作るクラス。 </param>
        /// <param name="random"> 乱数。 </param>
        public SpawnUnitUseCase(
            BattleEntity battle,
            IUnitMasterRepository unitRepository,
            CharacterFactory characterFactory,
            IRandomGateway random)
        {
            _battle = battle ?? throw new ArgumentNullException(nameof(battle));
            _unitRepository = unitRepository ?? throw new ArgumentNullException(nameof(unitRepository));
            _characterFactory = characterFactory ?? throw new ArgumentNullException(nameof(characterFactory));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>
        ///     ユニットを出す。戦闘中でない、ユニットが無い、兵力が足りないときは何もしない。
        /// </summary>
        /// <param name="unitId"> ユニットのID。 </param>
        /// <param name="spawned"> 出したミニオンを追加するリスト。 </param>
        /// <returns> 出せたならtrue。 </returns>
        public bool TryExecute(string unitId, List<CharacterEntity> spawned)
        {
            if (!_battle.IsRunning || !_unitRepository.TryGet(unitId, out UnitSpec unit))
            {
                return false;
            }

            if (!_battle.PlayerArmyPoint.TryConsume(unit.Cost))
            {
                return false;
            }

            foreach (UnitMemberSpec member in unit.Members)
            {
                SpawnMembers(member, spawned);
            }

            return true;
        }

        private const float SPAWN_OFFSET = 2.5f;
        private const float SPAWN_RADIUS = 1f;

        private readonly BattleEntity _battle;
        private readonly IUnitMasterRepository _unitRepository;
        private readonly CharacterFactory _characterFactory;
        private readonly IRandomGateway _random;

        /// <summary>
        ///     同じ種類のミニオンを人数分出す。
        /// </summary>
        /// <param name="member"> 種類と人数。 </param>
        /// <param name="spawned"> 出したミニオンを追加するリスト。 </param>
        private void SpawnMembers(UnitMemberSpec member, List<CharacterEntity> spawned)
        {
            for (int i = 0; i < member.Count; i++)
            {
                CharacterEntity character = _characterFactory.Create(
                    member.Kind,
                    BattleSide.Player,
                    GetSpawnPosition());
                _battle.AddCharacter(character);
                spawned.Add(character);
            }
        }

        /// <summary>
        ///     出現範囲の円の中から、位置を1つ選ぶ。
        /// </summary>
        /// <returns> 出現する位置。 </returns>
        private PositionValue GetSpawnPosition()
        {
            // 半径に平方根を使い、円の中心に偏らないようにする。
            float radius = SPAWN_RADIUS * MathF.Sqrt(_random.GetValue());
            float angle = 2f * MathF.PI * _random.GetValue();
            PositionValue castle = _battle.PlayerCastle.Center;

            // プレイヤーの城は縦方向のマイナス側にあるため、プラス方向がマップ中央になる。
            return new PositionValue(
                castle.X + radius * MathF.Cos(angle),
                castle.Z + SPAWN_OFFSET + radius * MathF.Sin(angle));
        }
    }
}
