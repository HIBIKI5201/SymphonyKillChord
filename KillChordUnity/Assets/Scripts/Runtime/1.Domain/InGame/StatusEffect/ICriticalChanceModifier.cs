using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;

namespace KillChord.Runtime.Domain.InGame.StatusEffect
{
    /// <summary>
    ///     クリティカル率を修正する状態効果を表すインターフェース。
    /// </summary>
    public interface ICriticalChanceModifier
    {
        /// <summary>
        ///     クリティカル率を修正する。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> 防御者です。 </param>
        /// <param name="criticalChance"> 現在のクリティカル率です。 </param>
        /// <returns> 修正後のクリティカル率です。 </returns>
        CriticalChance ModifyCriticalChance(
            IAttacker attacker, IDefender defender, CriticalChance criticalChance);
    }
}
