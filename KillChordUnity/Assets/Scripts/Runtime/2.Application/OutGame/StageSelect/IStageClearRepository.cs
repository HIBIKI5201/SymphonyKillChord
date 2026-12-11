using KillChord.Runtime.Domain.OutGame.StageSelect;
using System.Collections.Generic;

namespace KillChord.Runtime.Application.OutGame.StageSelect
{
    /// <summary>
    ///     クリア済みステージ ID の永続化データを読み取るリポジトリインターフェース。
    /// </summary>
    public interface IStageClearRepository
    {
        /// <summary>
        ///     クリア済みステージ ID のリストを取得する。
        /// </summary>
        /// <returns> クリア済みステージ ID のリスト。 </returns>
        IReadOnlyList<StageId> GetClearedStageIds();
    }
}
