using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.Application.InGame.Buff
{
    /// <summary>
    ///     被ダメージを一定割合軽減し続ける永続バフ。
    /// </summary>
    [NoAutoStaticsCleanup]
    public partial class DamageReductionBuff : StatusEffectBase, IIncomingDamageModifier
    {
        /// <summary>
        ///     被ダメージの軽減率と再付与時の扱いを指定して生成する。
        /// </summary>
        public DamageReductionBuff(float reductionRate, StatusEffectReapplyPolicy reapplyPolicy)
            : base(
                EFFECT_ID,
                StatusEffectCategory.Buff,
                StatusEffectDuration.UntilRemoved,
                reapplyPolicy)
        {
            _reductionRate = Mathf.Clamp01(reductionRate);
        }

        /// <inheritdoc />
        public AttackResult ModifyIncomingDamage(
            IAttacker attacker,
            IDefender defender,
            AttackResult result)
        {
            Damage damage =
                result.FinalDamage * (1f - _reductionRate);

            return result.WithFinalDamage(damage);
        }

        private static readonly StatusEffectId EFFECT_ID =
            new(nameof(DamageReductionBuff));

        private readonly float _reductionRate;
    }
}
