using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.Application.InGame.StatusEffect
{
    /// <summary>
    ///     被ダメージ増加のデバフ状態効果。
    /// </summary>
    [NoAutoStaticsCleanup]
    public partial class DamageTakenIncreaseDebuff : StatusEffectBase, IIncomingDamageModifier
    {
        /// <summary>
        ///     被ダメージの増加率・持続時間・再付与時の扱いを指定して生成する。
        /// </summary>
        public DamageTakenIncreaseDebuff(
            float increaseRate,
            float durationSeconds,
            StatusEffectReapplyPolicy reapplyPolicy)
            : base(
                EFFECT_ID,
                StatusEffectCategory.Debuff,
                StatusEffectDuration.FromSeconds(durationSeconds),
                reapplyPolicy)
        {
            if (!float.IsFinite(increaseRate) || increaseRate < 0f)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(increaseRate),
                    "被ダメージ増加率は0以上の有限の数でなければなりません。");
            }

            _increaseRate = increaseRate;
        }

        /// <summary> 状態効果の識別子。 </summary>
        public static StatusEffectId EffectId => EFFECT_ID;

        /// <summary>
        ///     最終ダメージに増加率を掛けて返す。
        /// </summary>
        public AttackResult ModifyIncomingDamage(IAttacker attacker, IDefender defender, AttackResult attackResult)
        {
            Damage damage = attackResult.FinalDamage * (1f + _increaseRate);

            return attackResult.WithFinalDamage(damage);
        }

        private static readonly StatusEffectId EFFECT_ID =
            new("Skill02.DamageTakenIncrease");

        private readonly float _increaseRate;
    }
}
