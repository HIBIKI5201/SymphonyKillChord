using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     攻撃に関する能力をまとめた値。それぞれの最低値を保つ。
    /// </summary>
    public readonly struct AttackSpecValue
    {
        /// <summary>
        ///     攻撃の能力を作成する。最低値を下回る値は最低値として扱う。
        /// </summary>
        /// <param name="attackPower"> 攻撃力。最低値は0。 </param>
        /// <param name="attackRange"> 攻撃距離（メートル）。最低値は0。 </param>
        /// <param name="attackSpeed"> 1秒間の攻撃回数。最低値は0。 </param>
        /// <param name="criticalChance"> クリティカル率（%）。最低値は0。 </param>
        /// <param name="criticalDamage"> クリティカル倍率。最低値は1。 </param>
        public AttackSpecValue(
            float attackPower,
            float attackRange,
            float attackSpeed,
            float criticalChance,
            float criticalDamage)
        {
            AttackPower = MathF.Max(0f, attackPower);
            AttackRange = MathF.Max(0f, attackRange);
            AttackSpeed = MathF.Max(0f, attackSpeed);
            CriticalChance = MathF.Max(0f, criticalChance);
            CriticalDamage = MathF.Max(MIN_CRITICAL_DAMAGE, criticalDamage);
        }

        /// <summary> 攻撃力。 </summary>
        public float AttackPower { get; }

        /// <summary> 攻撃距離（メートル）。 </summary>
        public float AttackRange { get; }

        /// <summary> 1秒間の攻撃回数。 </summary>
        public float AttackSpeed { get; }

        /// <summary> クリティカル率（%）。 </summary>
        public float CriticalChance { get; }

        /// <summary> クリティカル倍率。 </summary>
        public float CriticalDamage { get; }

        /// <summary> 攻撃できる能力か。攻撃速度が0なら攻撃しない。 </summary>
        public bool IsAttackable => AttackSpeed > 0f;

        /// <summary> 次の攻撃までの秒数。 </summary>
        public float AttackInterval => IsAttackable ? 1f / AttackSpeed : float.PositiveInfinity;

        private const float MIN_CRITICAL_DAMAGE = 1f;
    }
}
