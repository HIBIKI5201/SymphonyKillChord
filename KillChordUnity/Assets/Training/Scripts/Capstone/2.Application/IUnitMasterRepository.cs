using System.Collections.Generic;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     ユニットのマスタデータを取得する契約。
    /// </summary>
    public interface IUnitMasterRepository
    {
        /// <summary> すべてのユニット。カードを並べる順に入っている。 </summary>
        public IReadOnlyList<UnitSpec> Units { get; }

        /// <summary>
        ///     IDからユニットを探す。
        /// </summary>
        /// <param name="unitId"> ユニットのID。 </param>
        /// <param name="unit"> 見つかったユニット。 </param>
        /// <returns> 見つかったならtrue。 </returns>
        public bool TryGet(string unitId, out UnitSpec unit);
    }
}
