using KillChord.Runtime.Adaptor.Persistent.Achievement;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.View.OutGame.Achievement
{
    /// <summary>
    ///     実績の達成状況と一覧を保持し、変わったことをビューへ伝えるViewModel。
    /// </summary>
    public sealed class AchievementListViewModel : IAchievementListViewModel
    {
        /// <summary> 全体の達成状況が変わったときに発火します。 </summary>
        public event Action OnSummaryChanged;

        /// <summary> 一覧が変わったときに発火します。 </summary>
        public event Action OnItemsChanged;

        /// <summary> 解除した実績の数。 </summary>
        public int UnlockedCount { get; private set; }

        /// <summary> 実績の総数。 </summary>
        public int TotalCount { get; private set; }

        /// <summary> 達成率（0から1）。 </summary>
        public float CompletionRate { get; private set; }

        /// <summary> 表示する実績の一覧。 </summary>
        public IReadOnlyList<AchievementItemDto> Items { get; private set; } = Array.Empty<AchievementItemDto>();

        /// <summary>
        ///     全体の達成状況を反映する。
        /// </summary>
        /// <param name="summary"> 全体の達成状況。 </param>
        public void ApplySummary(in AchievementSummaryDto summary)
        {
            UnlockedCount = summary.UnlockedCount;
            TotalCount = summary.TotalCount;
            CompletionRate = summary.CompletionRate;
            OnSummaryChanged?.Invoke();
        }

        /// <summary>
        ///     絞り込んだ後の一覧を反映する。
        /// </summary>
        /// <param name="items"> 表示する実績の一覧。 </param>
        public void ApplyItems(IReadOnlyList<AchievementItemDto> items)
        {
            Items = items ?? Array.Empty<AchievementItemDto>();
            OnItemsChanged?.Invoke();
        }
    }
}
