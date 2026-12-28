namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績の分類。実績画面の絞り込みに使う。
    /// </summary>
    public enum AchievementCategory
    {
        /// <summary> ストーリー・進行。 </summary>
        Story = 0,
        /// <summary> ランク・やり込み。 </summary>
        Rank = 1,
        /// <summary> リズム戦闘・テクニック。 </summary>
        Rhythm = 2,
        /// <summary> キルコード・研究。 </summary>
        KillChord = 3,
    }
}
