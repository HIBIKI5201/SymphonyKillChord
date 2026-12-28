using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     実績の達成状況と一覧を画面へ渡す契約。
    /// </summary>
    public interface IAchievementListViewModel
    {
        /// <summary>
        ///     全体の達成状況を反映する。
        /// </summary>
        /// <param name="summary"> 全体の達成状況。 </param>
        void ApplySummary(in AchievementSummaryDto summary);

        /// <summary>
        ///     絞り込んだ後の一覧を反映する。
        /// </summary>
        /// <param name="items"> 表示する実績の一覧。 </param>
        void ApplyItems(IReadOnlyList<AchievementItemDto> items);
    }
}
