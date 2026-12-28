namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     実績全体の達成状況の表示内容。
    /// </summary>
    public readonly ref struct AchievementSummaryDto
    {
        /// <summary>
        ///     表示内容を初期化する。
        /// </summary>
        /// <param name="unlockedCount"> 解除した実績の数。 </param>
        /// <param name="totalCount"> 実績の総数。 </param>
        /// <param name="completionRate"> 達成率（0から1）。 </param>
        public AchievementSummaryDto(int unlockedCount, int totalCount, float completionRate)
        {
            UnlockedCount = unlockedCount;
            TotalCount = totalCount;
            CompletionRate = completionRate;
        }

        /// <summary> 解除した実績の数。 </summary>
        public int UnlockedCount { get; }

        /// <summary> 実績の総数。 </summary>
        public int TotalCount { get; }

        /// <summary> 達成率（0から1）。 </summary>
        public float CompletionRate { get; }
    }
}
