using KillChord.Runtime.Domain.InGame.Character;

namespace KillChord.Runtime.Application.InGame.Battle
{
    /// <summary>
    ///     Application 層から攻撃処理を呼び出すための窓口（実装はAdaptor層）。
    /// </summary>
    public interface IAttackExecutionPort
    {
        /// <summary>
        ///     Applicationから攻撃処理を呼び出すためのもの。
        /// </summary>
        void Execute(int beatType, bool isJustHit);
        /// <summary>
        ///     攻撃対象を渡す。
        /// </summary>
        /// <param name="beatType"> </param>
        /// <param name="target"> 攻撃対象のキャラクターエンティティ </param>
        /// <param name="isJustHit"> ジャストヒットかどうか </param>
        void Execute(int beatType, CharacterEntity target, bool isJustHit);
    }
}