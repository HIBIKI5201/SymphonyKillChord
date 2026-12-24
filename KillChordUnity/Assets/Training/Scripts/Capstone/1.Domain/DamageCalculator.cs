namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     ダメージを計算する。
    ///     <para> 乱数を引かず、結果だけを受け取る。同じ入力なら必ず同じ結果になる。 </para>
    /// </summary>
    public static class DamageCalculator
    {
        /// <summary>
        ///     総ダメージを計算する。
        ///     <para> 総ダメージ = 攻撃力 × クリティカル倍率（成功時だけ） ÷ 防御力。 </para>
        /// </summary>
        /// <param name="attack"> 攻撃側の能力。 </param>
        /// <param name="defence"> 防御側の防御力。 </param>
        /// <param name="isCritical"> クリティカルが起きたか。 </param>
        /// <returns> 総ダメージ。 </returns>
        public static float Calculate(in AttackSpecValue attack, DefenceValue defence, bool isCritical)
        {
            float power = isCritical ? attack.AttackPower * attack.CriticalDamage : attack.AttackPower;
            return power / defence.Value;
        }
    }
}
