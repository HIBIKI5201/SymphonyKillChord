using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;

namespace KillChord.Runtime.Domain.InGame.StatusEffect
{
    /// <summary>
    ///     キャラクターが保持する状態効果を管理するシステムの共通インターフェース。
    /// </summary>
    public interface IStatusEffectSystem
    {
        /// <summary> 状態効果を追加します。 </summary>
        void Add(IStatusEffect statusEffect);

        /// <summary> 指定した状態効果を削除します。 </summary>
        void Remove(IStatusEffect statusEffect);

        /// <summary> すべての状態効果をクリアします。 </summary>
        void Clear();

        /// <summary>
        ///     状態効果の残り時間を進め、期限が切れた効果を取り除いて通知します。
        ///     <para> 期限切れの処理はここだけで行い、取得や補正の呼び出しでは状態を変えません。 </para>
        /// </summary>
        /// <param name="deltaTime"> 進める時間（秒）です。 </param>
        void Tick(float deltaTime);

        /// <summary> 与ダメージ補正を適用します。 </summary>
        AttackResult ApplyOutgoingDamageModifiers(
            IAttacker attacker,
            IDefender defender,
            AttackResult attackResult);

        /// <summary> 被ダメージ補正を適用します。 </summary>
        AttackResult ApplyIncomingDamageModifiers(
            IAttacker attacker,
            IDefender defender,
            AttackResult attackResult);

        /// <summary>
        ///     ダメージを与えたことを通知します。
        /// </summary>
        /// <param name="context"> ダメージが与えられた際のコンテキスト情報。 </param>
        void NotifyDamageDealt(in DamageDealtContext context);

        /// <summary>
        ///     ダメージを受けたことを通知します。
        /// </summary>
        /// <param name="context"> ダメージが受けられた際のコンテキスト情報。 </param>
        void NotifyDamageTaken(in DamageTakenContext context);

        /// <summary>
        ///     指定した状態効果を取得します。
        /// </summary>
        /// <param name="id"> 取得する状態効果のID </param>
        /// <param name="statusEffect"> 取得した状態効果 </param>
        /// <returns> 状態効果が存在する場合はtrue、それ以外の場合はfalse </returns>
        bool TryGet(StatusEffectId id, out IStatusEffect statusEffect);

        /// <summary>
        ///     クリティカルダメージ倍率補正を適用します。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> 防御者です。 </param>
        /// <param name="criticalDamageMultiplier"> 現在のクリティカルダメージ倍率です。 </param>
        /// <returns> 修正後のクリティカルダメージ倍率です。 </returns>
        float ApplyCriticalDamageMultiplierModifiers(
            IAttacker attacker, IDefender defender, float criticalDamageMultiplier);

        /// <summary>
        ///     クリティカル率補正を適用します。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> 防御者です。 </param>
        /// <param name="criticalChance"> 現在のクリティカル率です。 </param>
        /// <returns> 修正後のクリティカル率です。 </returns>
        CriticalChance ApplyCriticalChanceModifiers(
            IAttacker attacker, IDefender defender, CriticalChance criticalChance);

        /// <summary>
        ///     攻撃力補正を適用します。
        /// </summary>
        /// <param name="attacker"> 攻撃者です。 </param>
        /// <param name="defender"> 防御者です。 </param>
        /// <param name="attackPower"> 現在の攻撃力です。 </param>
        /// <returns> 修正後の攻撃力です。 </returns>
        Damage ApplyAttackPowerModifiers(
            IAttacker attacker, IDefender defender, Damage attackPower);
    }
}
