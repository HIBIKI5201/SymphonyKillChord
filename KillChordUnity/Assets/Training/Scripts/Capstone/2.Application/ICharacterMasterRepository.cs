using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     ミニオンのマスタデータを取得する契約。
    /// </summary>
    public interface ICharacterMasterRepository
    {
        /// <summary>
        ///     種類からミニオンの能力を探す。
        /// </summary>
        /// <param name="kind"> ミニオンの種類。 </param>
        /// <param name="spec"> 見つかった能力。 </param>
        /// <returns> 見つかったならtrue。 </returns>
        public bool TryGet(CharacterKind kind, out CharacterSpec spec);
    }
}
