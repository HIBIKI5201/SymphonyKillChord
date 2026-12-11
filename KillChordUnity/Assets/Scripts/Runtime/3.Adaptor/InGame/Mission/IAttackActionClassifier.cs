using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     1回の攻撃を、ミッションへ通知する拍子の攻撃とJust攻撃の行動に分けるインターフェースです。
    /// </summary>
    public interface IAttackActionClassifier
    {
        /// <summary>
        ///     攻撃の判定結果から、通知する行動を加えます。汎用の<see cref="MissionActionKind.Attack"/>は加えません。
        /// </summary>
        /// <param name="beatType"> 攻撃の判定で決まった拍子です。 </param>
        /// <param name="isJustHit"> 攻撃の判定でJustだった場合はtrueです。 </param>
        /// <param name="actions"> 行動を加える先です。 </param>
        void Classify(BeatType beatType, bool isJustHit, List<MissionActionKind> actions);
    }
}
