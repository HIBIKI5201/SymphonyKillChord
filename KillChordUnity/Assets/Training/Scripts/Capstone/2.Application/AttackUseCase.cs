using System;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     ミニオン1体の攻撃を1回行う。
    /// </summary>
    public sealed class AttackUseCase
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="random"> 乱数。 </param>
        public AttackUseCase(IRandomGateway random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>
        ///     攻撃できる状態なら、対象にダメージを与える。
        /// </summary>
        /// <param name="attacker"> 攻撃するミニオン。 </param>
        /// <param name="target"> 攻撃の対象。 </param>
        /// <returns> 攻撃したならtrue。 </returns>
        public bool TryExecute(CharacterEntity attacker, IBattleTarget target)
        {
            if (!attacker.CanAttack || target.IsDead || !attacker.IsInAttackRange(target))
            {
                return false;
            }

            AttackSpecValue attack = attacker.Attack;
            bool isCritical = _random.GetValue() * PERCENT_MAX < attack.CriticalChance;
            target.TakeDamage(DamageCalculator.Calculate(in attack, target.Defence, isCritical));
            attacker.RecordAttack();
            return true;
        }

        private const float PERCENT_MAX = 100f;

        private readonly IRandomGateway _random;
    }
}
