using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using KillChord.Runtime.Utility.Diagnostics;
using System;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.Application.InGame.Buff
{
    /// <summary>
    ///     与えたダメージに応じてバリアを獲得するバフです。
    ///     効果時間が切れたら、獲得したバリアを全て消す。
    /// </summary>
    [NoAutoStaticsCleanup]
    public partial class BarrierGainBuff : StatusEffectBase, IDamageDealtHandler, IStatusEffectExpiredHandler
    {
        /// <summary>
        ///     所有者・バリア獲得率・持続時間・再付与時の扱い・バリア上限を指定して生成する。
        /// </summary>
        public BarrierGainBuff(CharacterEntity owner,
            float barrierGainRate,
            float durationSeconds,
            StatusEffectReapplyPolicy reapplyPolicy,
            float barrierCap = float.PositiveInfinity)
            : base(
                EFFECT_ID,
                StatusEffectCategory.Buff,
                StatusEffectDuration.FromSeconds(durationSeconds),
                reapplyPolicy)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));

            if (!float.IsFinite(barrierGainRate) || barrierGainRate < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(barrierGainRate),
                    "バリア獲得率は0以上の有限の数でなければなりません。");
            }

            if (!float.IsPositiveInfinity(barrierCap) && (!float.IsFinite(barrierCap) || barrierCap < 0f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(barrierCap),
                    "バリア上限は0以上の有限の数、または正の無限大でなければなりません。");
            }

            _barrierGainRate = barrierGainRate;
            _barrierCap = barrierCap;
        }

        /// <summary> 状態効果の識別子。 </summary>
        public static StatusEffectId EffectId => EFFECT_ID;

        /// <summary>
        ///     所有者が与えたダメージに応じてバリアを獲得する。
        ///     攻撃者が所有者でない場合は何もしない。
        /// </summary>
        public void OnDamageDealt(in DamageDealtContext context)
        {
            if (!ReferenceEquals(context.Attacker, _owner))
            {
                return;
            }

            float appliedDamage = context.AttackResult.AppliedDamage.Value;

            if (appliedDamage <= 0)
            {
                return;
            }

            float barrierAmount = appliedDamage * _barrierGainRate;
            if (float.IsFinite(_barrierCap))
            {
                // 既存のバリア値が上限を超えないよう追加量を丸める。
                float remainingCap = Math.Max(0f, _barrierCap - _owner.CurrentBarrier);
                barrierAmount = Math.Min(barrierAmount, remainingCap);
            }

            if (barrierAmount <= 0f)
            {
                return;
            }

            _owner.AddBarrier(barrierAmount);


            DevLog.Log($"[Skill04] バリア獲得: {barrierAmount}");
        }

        /// <summary>
        ///     効果時間が切れたら所有者のバリアを全て消す。
        ///     重ねがけした同じバフがまだ残っている場合は消さない。
        /// </summary>
        public void OnExpired()
        {
            if (_owner.StatusEffectSystem.TryGet(EFFECT_ID, out _))
            {
                return;
            }

            _owner.ClearBarrier();

            DevLog.Log("[Skill04] バフの効果時間が切れたためバリアを消去");
        }

        private static readonly StatusEffectId EFFECT_ID =
            new("Skill04.BarrierGainBuff");

        private readonly CharacterEntity _owner;
        private readonly float _barrierGainRate;
        private readonly float _barrierCap;
    }
}
