using KillChord.Runtime.Domain.InGame.Battle;
using System;

namespace KillChord.Runtime.Application.InGame.Battle
{
    /// <summary>
    ///     武器ごとのダメージ倍率を適用する攻撃処理ステップ。
    ///     拍子ごとの倍率は攻撃定義データが持つため、このステップは拍子の数値を参照しない。
    ///     ジャスト入力時のダメージ倍率もこのステップで適用する。
    /// </summary>
    [Serializable]
    public class WeaponDamageStep : IAttackStep
    {
        /// <summary>
        ///     攻撃処理ステップを実行する。
        /// </summary>
        /// <param name="context"> 攻撃処理の文脈。 </param>
        /// <returns> 倍率を適用した攻撃処理の文脈。 </returns>
        public AttackStepContext Execute(in AttackStepContext context)
        {
            float resultDamage = context.Damage.Value;

            if (context.IsWeaponDamageMultiplierApplied)
            {
                resultDamage *= context.AttackDefinition.WeaponDamageMultiplier;
            }

            // スキル入力のJustボーナスを使うスキルは、Just倍率の代わりにJustの割合で効果が決まる。
            if (context.IsJustHit && context.IsJustDamageMultiplierApplied)
            {
                resultDamage *= context.AttackDefinition.JustDamageMultiplier;
            }

            return new AttackStepContext(new Damage(resultDamage), context.CriticalCount, context);
        }
    }
}
