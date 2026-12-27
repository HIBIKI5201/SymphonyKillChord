using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Application.InGame.Target;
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
    ///     クリティカルダメージ倍率とクリティカル率を変更するフィールドバフです。
    /// </summary>
    [NoAutoStaticsCleanup]
    public partial class CriticalDamageFieldBuff : StatusEffectBase, ICriticalDamageMultiplierModifier, ICriticalChanceModifier
    {
        /// <summary>
        ///     範囲判定・効果範囲・会心ダメージ倍率・持続時間・再付与時の扱い・クリティカル率加算値を指定して生成する。
        /// </summary>
        public CriticalDamageFieldBuff(
            IPlayerTargetRangeQuery rangeQuery,
            float range,
            float criticalDamageMultiplier,
            float durationSeconds,
            StatusEffectReapplyPolicy reapplyPolicy,
            float criticalChanceBonus = 0f)
            : base(EFFECT_ID,
                  StatusEffectCategory.Buff,
                  StatusEffectDuration.FromSeconds(durationSeconds),
                  reapplyPolicy)
        {
            _rangeQuery = rangeQuery ?? throw new ArgumentNullException(nameof(rangeQuery));

            if (!float.IsFinite(range) ||
                range <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(range),
                    "フィールド範囲は正の有限の値でなければなりません。");
            }

            if (!float.IsFinite(criticalDamageMultiplier) ||
                criticalDamageMultiplier <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(criticalDamageMultiplier),
                    "クリティカルダメージ倍率は正の有限の値でなければなりません。");
            }

            if (!float.IsFinite(criticalChanceBonus) ||
                criticalChanceBonus < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(criticalChanceBonus),
                    "クリティカル率加算値は0以上の有限の値でなければなりません。");
            }

            _range = range;
            _criticalDamageMultiplier = criticalDamageMultiplier;
            _criticalChanceBonus = criticalChanceBonus;
        }

        /// <summary> 状態効果の識別子。 </summary>
        public static StatusEffectId EffectId => EFFECT_ID;

        /// <summary>
        ///     防御者が効果範囲内にいる場合、会心ダメージ倍率を上書きする。
        /// </summary>
        public float ModifyCriticalDamageMultiplier(IAttacker attacker, IDefender defender, float criticalDamageMultiplier)
        {
            // 防御者がプレイヤーキャラクターでない場合、クリティカルダメージ倍率を変更しない
            if (defender is not CharacterEntity target)
            {
                return criticalDamageMultiplier;
            }

            // 防御者がプレイヤーキャラクターで、かつ攻撃者がプレイヤーキャラクターの範囲内にいない場合、クリティカルダメージ倍率を変更しない
            if (!_rangeQuery.IsWithinRange(target, _range))
            {
                return criticalDamageMultiplier;
            }

            DevLog.Log("[Skill09] クリティカルダメージ倍率を " + _criticalDamageMultiplier + " 倍に変更します。");

            return _criticalDamageMultiplier;
        }

        /// <summary>
        ///     防御者が効果範囲内にいる場合、クリティカル率を加算する。
        /// </summary>
        public CriticalChance ModifyCriticalChance(IAttacker attacker, IDefender defender, CriticalChance criticalChance)
        {
            if (_criticalChanceBonus <= 0f || defender is not CharacterEntity target)
            {
                return criticalChance;
            }

            if (!_rangeQuery.IsWithinRange(target, _range))
            {
                return criticalChance;
            }

            return new CriticalChance(criticalChance.Value + _criticalChanceBonus);
        }

        private static readonly StatusEffectId EFFECT_ID =
            new StatusEffectId("Skill09.CriticalDamageFieldBuff");

        private readonly IPlayerTargetRangeQuery _rangeQuery;
        private readonly float _range;
        private readonly float _criticalDamageMultiplier;
        private readonly float _criticalChanceBonus;
    }
}
