namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績の条件に使う値の種類。
    /// </summary>
    public enum AchievementConditionKind
    {
        /// <summary> 指定したステージをクリアした回数の有無（0か1）。セーブデータから求める。 </summary>
        StageClear = 0,
        /// <summary> Sランクを獲得したステージの数。セーブデータから求める。 </summary>
        SRankStageCount = 1,
        /// <summary> 最もレベルの高いスキルのレベル。セーブデータから求める。 </summary>
        HighestSkillLevel = 2,
        /// <summary> 解放したスキルツリーのノードの数。セーブデータから求める。 </summary>
        UnlockedSkillNodeCount = 3,
        /// <summary> 被ダメージ0でバトルステージをクリアした回数の有無（0か1）。戦闘の終了時に記録する。 </summary>
        NoDamageClear = 4,
        /// <summary> 1ステージ内の最大コンボ数。戦闘の終了時に記録する。 </summary>
        MaxCombo = 5,
        /// <summary> ジャスト回避の累計回数。戦闘中に数える。 </summary>
        JustDodgeCount = 6,
        /// <summary> 敵の累計撃破数。戦闘中に数える。 </summary>
        EnemyDefeatCount = 7,
        /// <summary> スキルの累計発動回数。戦闘中に数える。 </summary>
        SkillExecutionCount = 8,
    }
}
