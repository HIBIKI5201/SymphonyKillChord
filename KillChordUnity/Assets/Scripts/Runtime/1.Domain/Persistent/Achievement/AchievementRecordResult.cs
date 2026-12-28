namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績の進み具合を記録した結果。
    /// </summary>
    public enum AchievementRecordResult
    {
        /// <summary> 変化なし。 </summary>
        Unchanged = 0,
        /// <summary> 進み具合だけが変わった。 </summary>
        Progressed = 1,
        /// <summary> 新しく解除した。 </summary>
        Unlocked = 2,
    }
}
