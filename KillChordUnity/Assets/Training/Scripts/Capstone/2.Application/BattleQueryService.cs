using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     表示に必要な戦闘の状態を、書き換えられない形で返す。
    /// </summary>
    public sealed class BattleQueryService
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="battle"> 戦闘の状態。 </param>
        /// <param name="unitRepository"> ユニットのマスタデータ。 </param>
        public BattleQueryService(BattleEntity battle, IUnitMasterRepository unitRepository)
        {
            _battle = battle ?? throw new ArgumentNullException(nameof(battle));
            _unitRepository = unitRepository ?? throw new ArgumentNullException(nameof(unitRepository));
        }

        /// <summary> すべてのユニット。 </summary>
        public IReadOnlyList<UnitSpec> Units => _unitRepository.Units;

        /// <summary> 現在の兵力。 </summary>
        public float ArmyPoint => _battle.PlayerArmyPoint.Current;

        /// <summary> 兵力の上限。 </summary>
        public float ArmyPointMax => _battle.PlayerArmyPoint.Max;

        /// <summary> プレイヤーの城の体力。 </summary>
        public HealthValue PlayerCastleHealth => _battle.PlayerCastle.Health;

        /// <summary> 敵の城の体力。 </summary>
        public HealthValue EnemyCastleHealth => _battle.EnemyCastle.Health;

        /// <summary> 戦場にいるミニオンの数。 </summary>
        public int CharacterCount => _battle.Characters.Count;

        /// <summary> 戦闘中か。 </summary>
        public bool IsRunning => _battle.IsRunning;

        /// <summary> プレイヤーが勝ったか。 </summary>
        public bool IsPlayerVictory => _battle.IsPlayerVictory;

        /// <summary>
        ///     ユニットを出せるかを返す。
        /// </summary>
        /// <param name="unit"> 調べるユニット。 </param>
        /// <returns> 戦闘中で、兵力が足りているならtrue。 </returns>
        public bool CanSpawn(in UnitSpec unit)
        {
            return _battle.IsRunning && _battle.PlayerArmyPoint.CanConsume(unit.Cost);
        }

        private readonly BattleEntity _battle;
        private readonly IUnitMasterRepository _unitRepository;
    }
}
