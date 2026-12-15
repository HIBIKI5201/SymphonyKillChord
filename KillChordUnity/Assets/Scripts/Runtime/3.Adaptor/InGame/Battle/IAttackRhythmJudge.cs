using KillChord.Runtime.Domain.InGame.Music;

namespace KillChord.Runtime.Adaptor.InGame.Battle
{
    /// <summary>
    ///     攻撃の拍子とジャスト成否を、直前の入力からの間隔とは別の基準で決め直すインターフェースです。
    /// </summary>
    public interface IAttackRhythmJudge
    {
        /// <summary>
        ///     間隔で決まった判定をもとに、攻撃に使う拍子とジャスト成否を決めます。
        /// </summary>
        /// <param name="beatType"> 直前の入力からの間隔で決まった拍子です。 </param>
        /// <param name="isJustHit"> 直前の入力からの間隔でジャストだった場合はtrueです。 </param>
        /// <param name="isJudgedJustHit"> 攻撃に使うジャスト成否です。 </param>
        /// <returns> 攻撃に使う拍子です。 </returns>
        BeatType Judge(BeatType beatType, bool isJustHit, out bool isJudgedJustHit);
    }
}
