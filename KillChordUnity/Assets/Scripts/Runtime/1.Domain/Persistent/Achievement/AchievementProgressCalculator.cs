using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.Persistent.Savedata;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績の達成率と、セーブデータから求める条件の値を計算する。
    /// </summary>
    public static class AchievementProgressCalculator
    {
        /// <summary>
        ///     達成率を0から1の範囲で計算する。
        /// </summary>
        /// <param name="unlockedCount"> 解除した実績の数。 </param>
        /// <param name="totalCount"> 実績の総数。 </param>
        /// <returns> 達成率。総数が0以下の場合は0。 </returns>
        public static float CalculateCompletionRate(int unlockedCount, int totalCount)
        {
            return totalCount <= 0
                ? 0f
                : Math.Clamp((float)unlockedCount / totalCount, 0f, 1f);
        }

        /// <summary>
        ///     セーブデータから求められる条件かどうかを判定する。
        /// </summary>
        /// <param name="conditionKind"> 条件に使う値の種類。 </param>
        /// <returns> セーブデータだけで値が決まる場合はtrue。 </returns>
        public static bool IsSaveDataCondition(AchievementConditionKind conditionKind)
        {
            return conditionKind is AchievementConditionKind.StageClear
                or AchievementConditionKind.SRankStageCount
                or AchievementConditionKind.HighestSkillLevel
                or AchievementConditionKind.UnlockedSkillNodeCount;
        }

        /// <summary>
        ///     セーブデータから条件の値を計算する。
        /// </summary>
        /// <param name="saveData"> セーブデータ。 </param>
        /// <param name="definition"> 実績の定義。 </param>
        /// <returns> 条件の値。 </returns>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合。 </exception>
        /// <exception cref="ArgumentOutOfRangeException"> セーブデータから求められない条件の場合。 </exception>
        public static int CalculateSaveDataValue(SaveData saveData, AchievementDefinition definition)
        {
            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return definition.ConditionKind switch
            {
                AchievementConditionKind.StageClear =>
                    saveData.StageProgress.IsStageCleared(definition.StageId) ? 1 : 0,
                AchievementConditionKind.SRankStageCount => CountSRankStages(saveData.StageProgress),
                AchievementConditionKind.HighestSkillLevel => FindHighestSkillLevel(saveData.SkillBuild),
                AchievementConditionKind.UnlockedSkillNodeCount => CountUnlockedSkillNodes(saveData.SkillUnlock),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(definition),
                    definition.ConditionKind,
                    "セーブデータから求められない条件です。"),
            };
        }

        /// <summary>
        ///     達成した評価条件の数がSランクに届いているステージを数える。
        /// </summary>
        /// <param name="stageProgress"> ステージの進行状況。 </param>
        /// <returns> Sランクのステージの数。 </returns>
        private static int CountSRankStages(StageProgressData stageProgress)
        {
            int count = 0;
            IReadOnlyList<StageClearData> clearDatas = stageProgress.ClearDatas;
            for (int i = 0; i < clearDatas.Count; i++)
            {
                StageClearData clearData = clearDatas[i];
                if (clearData != null
                    && StageRankCalculator.Calculate(clearData.AchievedEvaluationIds.Count) == StageRank.S)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        ///     最もレベルの高いスキルのレベルを探す。
        /// </summary>
        /// <param name="skillBuild"> スキル構成。 </param>
        /// <returns> 最も高いレベル。記録が無い場合は0。 </returns>
        private static int FindHighestSkillLevel(SkillBuildData skillBuild)
        {
            int highestLevel = 0;
            IReadOnlyList<SkillLevelEntry> skillLevels = skillBuild.SkillLevels;
            for (int i = 0; i < skillLevels.Count; i++)
            {
                if (skillLevels[i] != null)
                {
                    highestLevel = Math.Max(highestLevel, skillLevels[i].Level);
                }
            }

            return highestLevel;
        }

        /// <summary>
        ///     解放したスキルツリーのノードを数える。
        /// </summary>
        /// <param name="skillUnlock"> スキルの解放情報。 </param>
        /// <returns> 解放したノードの数。 </returns>
        private static int CountUnlockedSkillNodes(SkillUnlockData skillUnlock)
        {
            // 強化できるノードは強化した回数だけ同じIDが入るため、重複を除いて数える。
            return skillUnlock.UnlockedSkillNodeIds == null
                ? 0
                : new HashSet<int>(skillUnlock.UnlockedSkillNodeIds).Count;
        }
    }
}
