namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     実績画面で一覧を絞り込む種類を表す列挙型。
    /// </summary>
    public enum AchievementFilterKind
    {
        /// <summary> すべて。 </summary>
        All,
        /// <summary> ストーリー・進行。 </summary>
        Story,
        /// <summary> ランク・やり込み。 </summary>
        Rank,
        /// <summary> リズム戦闘・テクニック。 </summary>
        Rhythm,
        /// <summary> キルコード・研究。 </summary>
        KillChord,
    }
}
