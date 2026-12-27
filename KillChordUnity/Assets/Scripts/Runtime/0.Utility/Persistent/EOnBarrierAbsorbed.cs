using System;

namespace KillChord.Runtime.Utility.Persistent
{
    /// <summary>
    ///     イベント定義：バリアがダメージを吸収した時。
    /// </summary>
    public readonly struct EOnBarrierAbsorbed : IEvent
    {
        /// <summary> バリアで攻撃を受けたキャラクターのID。 </summary>
        public readonly Guid DefenderId;

        /// <summary> 攻撃したキャラクターのID。キャラクター以外の攻撃では <see cref="Guid.Empty"/>。 </summary>
        public readonly Guid AttackerId;

        /// <summary> バリアが吸収したダメージ。 </summary>
        public readonly float AbsorbedDamage;

        /// <summary>
        ///     バリア吸収イベントを生成する。
        /// </summary>
        /// <param name="defenderId"> バリアで攻撃を受けたキャラクターのID。 </param>
        /// <param name="attackerId"> 攻撃したキャラクターのID。 </param>
        /// <param name="absorbedDamage"> バリアが吸収したダメージ。 </param>
        public EOnBarrierAbsorbed(Guid defenderId, Guid attackerId, float absorbedDamage)
        {
            DefenderId = defenderId;
            AttackerId = attackerId;
            AbsorbedDamage = absorbedDamage;
        }
    }
}
