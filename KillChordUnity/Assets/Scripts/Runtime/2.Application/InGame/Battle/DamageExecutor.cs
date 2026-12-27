using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Utility.Persistent;
using System;

namespace KillChord.Runtime.Application.InGame.Battle
{
    /// <summary>
    ///     ダメージ計算を実行するユーティリティクラス。
    /// </summary>
    public static class DamageExecutor
    {
        /// <summary>
        ///     通常のダメージ計算を実行します。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> 防御者です。 </param>
        /// <param name="attackResult"> 攻撃結果です。 </param>
        /// <param name="attackType"> 攻撃タイプです。 </param>
        /// <param name="notifyNormalDamage"> 通常ダメージを通知するかどうかを示す値です。 </param>
        /// <param name="confirmedDamage"> 与ダメージ倍率を掛け、全ての計算（被ダメージの補正・バリアの吸収を含む）のあとに加算する確定ダメージです。 </param>
        /// <returns> 計算結果の攻撃結果です。 </returns>
        public static AttackResult Execute(
            IAttacker attacker,
            IDefender defender,
            AttackResult attackResult,
            DamageAttackType attackType,
            bool notifyNormalDamage = false,
            Damage confirmedDamage = default)
        {
            return ExecuteInternal(attacker, defender, attackResult, attackType, true, notifyNormalDamage, confirmedDamage);
        }

        /// <summary>
        ///     派生ダメージ計算を実行します。
        ///     攻撃者のステータス効果によるダメージ修正は適用されません。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> 防御者です。 </param>
        /// <param name="attackResult"> 攻撃結果です。 </param>
        /// <param name="attackType"> 攻撃タイプです。 </param>
        /// <returns> 計算結果の攻撃結果です。 </returns>
        public static AttackResult ExecuteDerived(
            IAttacker attacker,
            IDefender defender,
            AttackResult attackResult,
            DamageAttackType attackType)
        {
            return ExecuteInternal(attacker, defender, attackResult, attackType, false, false, default);
        }

        /// <summary>
        ///     ダメージ計算を実行します。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> 防御者です。 </param>
        /// <param name="attackResult"> 攻撃結果です。 </param>
        /// <param name="attackType"> 攻撃タイプです。 </param>
        /// <param name="applyOutgoingModifiers"> 攻撃者のステータス効果によるダメージ修正を適用するかどうかを示す値です。 </param>
        /// <param name="notifyNormalDamage"> 通常ダメージを通知するかどうかを示す値です。 </param>
        /// <param name="confirmedDamage"> 全ての計算のあとに加算する確定ダメージです。 </param>
        /// <returns> 計算結果の攻撃結果です。 </returns>
        public static AttackResult ExecuteInternal(
            IAttacker attacker,
            IDefender defender,
            AttackResult attackResult,
            DamageAttackType attackType,
            bool applyOutgoingModifiers,
            bool notifyNormalDamage,
            Damage confirmedDamage)
        {
            if (attacker == null)
            {
                throw new ArgumentNullException(nameof(attacker));
            }

            if (defender == null)
            {
                throw new ArgumentNullException(nameof(defender));
            }

            var result = attackResult;

            // キャラクターのステータス効果によるダメージ修正を適用する
            if (applyOutgoingModifiers)
            {
                result = attacker.StatusEffectSystem.ApplyOutgoingDamageModifiers(
                    attacker, defender, result);

                // 確定ダメージにも与ダメージ倍率のバフを掛ける。
                confirmedDamage = ApplyOutgoingModifiersToConfirmedDamage(
                    attacker, defender, attackResult, confirmedDamage);
            }

            result = defender.StatusEffectSystem.ApplyIncomingDamageModifiers(
                attacker, defender, result);

            // バリアを持つ防御者の場合、バリアでダメージを吸収する
            Damage damageToHealth = result.FinalDamage;
            Damage barrierDamage = default;

            if (defender.IsDamageable &&
                defender is IBarrierHolder barrierHolder)
            {
                damageToHealth = barrierHolder.AbsorbBarrier(result.FinalDamage, out barrierDamage);
            }

            // 確定ダメージは、与ダメージ倍率を掛けたうえで、被ダメージの補正とバリアの吸収のあとに加算する（下限への引き上げではない）。
            if (confirmedDamage.Value > 0f && defender.IsDamageable)
            {
                damageToHealth = new Damage(damageToHealth.Value + confirmedDamage.Value);
            }

            Damage appliedDamage = default;

            // 防御者がダメージを受けることができる場合、またはダメージが0より大きい場合にのみ、ダメージを適用する
            if (damageToHealth.Value > 0f ||
                !defender.IsDamageable)
            {
                appliedDamage = defender.TakeDamage(damageToHealth);
            }

            // 攻撃結果にバリアダメージと適用されたダメージを設定する
            result = result
                .WithBarrierDamage(barrierDamage)
                .WithAppliedDamage(appliedDamage);

            NotifySkillDamage(defender, result, attackType, notifyNormalDamage);
            NotifyBarrierAbsorbed(attacker, defender, barrierDamage);

            // 攻撃者と防御者のステータス効果システムにダメージを通知する
            defender.StatusEffectSystem.NotifyDamageTaken(
                new DamageTakenContext(
                    attacker,
                    defender,
                    result,
                    attackType));
            attacker.StatusEffectSystem.NotifyDamageDealt(
                new DamageDealtContext(
                    attacker,
                    defender,
                    result,
                    attackType));

            return result;
        }

        /// <summary>
        ///     確定ダメージに攻撃者の与ダメージ補正を適用します。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> 防御者です。 </param>
        /// <param name="attackResult"> 補正前の攻撃結果です。会心などの情報を補正へ渡すために使います。 </param>
        /// <param name="confirmedDamage"> 補正前の確定ダメージです。 </param>
        /// <returns> 補正後の確定ダメージです。 </returns>
        private static Damage ApplyOutgoingModifiersToConfirmedDamage(
            IAttacker attacker,
            IDefender defender,
            in AttackResult attackResult,
            Damage confirmedDamage)
        {
            if (confirmedDamage.Value <= 0f)
            {
                return confirmedDamage;
            }

            // 確定ダメージを最終ダメージとした攻撃結果に、通常のダメージと同じ補正を掛ける。
            AttackResult confirmedResult = attacker.StatusEffectSystem.ApplyOutgoingDamageModifiers(
                attacker, defender, attackResult.WithFinalDamage(confirmedDamage));

            return confirmedResult.FinalDamage;
        }

        /// <summary>
        ///     バリアがダメージを吸収したことを通知します。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> ダメージを受ける防御者です。 </param>
        /// <param name="barrierDamage"> バリアが吸収したダメージです。 </param>
        private static void NotifyBarrierAbsorbed(IAttacker attacker, IDefender defender, Damage barrierDamage)
        {
            if (barrierDamage.Value <= 0f || defender is not CharacterEntity defenderCharacter)
            {
                return;
            }

            Guid attackerId = attacker is CharacterEntity attackerCharacter ? attackerCharacter.Id : Guid.Empty;
            EventBus<EOnBarrierAbsorbed>.Raise(
                new EOnBarrierAbsorbed(defenderCharacter.Id, attackerId, barrierDamage.Value));
        }

        /// <summary>
        ///     スキルダメージを通知します。
        /// </summary>
        /// <param name="defender"> ダメージを受ける防御者です。 </param>
        /// <param name="attackResult"> 攻撃結果です。 </param>
        /// <param name="attackType"> 攻撃タイプです。 </param>
        /// <param name="notifyNormalDamage"> 通常ダメージを通知するかどうかを示す値です。 </param>
        private static void NotifySkillDamage(
            IDefender defender,
            in AttackResult attackResult,
            DamageAttackType attackType,
            bool notifyNormalDamage)
        {
            // スキルダメージ、感染ダメージ、または通常ダメージで通知が有効な場合にのみ通知する
            bool shouldNotify =
                attackType == DamageAttackType.Skill ||
                attackType == DamageAttackType.Infection ||
                attackType == DamageAttackType.Normal && notifyNormalDamage;

            if (!shouldNotify)
            {
                return;
            }

            if (defender is not CharacterEntity character)
            {
                return;
            }

            EventBus<EOnTakeDamage>.Raise(
                new EOnTakeDamage(
                    attackResult.AppliedDamage.Value,
                    attackResult.IsCritical,
                    attackResult.IsJustHit,
                    character.Id,
                    attackType));
        }
    }
}
