using System;

namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績1件の定義。マスターデータから作り、実行中は変わらない。
    /// </summary>
    public sealed class AchievementDefinition
    {
        /// <summary>
        ///     実績の定義を初期化する。
        /// </summary>
        /// <param name="id"> 実績ID。 </param>
        /// <param name="category"> 分類。 </param>
        /// <param name="displayName"> 実績名（日本語）。 </param>
        /// <param name="conditionText"> 解除条件の文（日本語）。 </param>
        /// <param name="conditionKind"> 条件に使う値の種類。 </param>
        /// <param name="stageId"> 対象のステージID。<see cref="AchievementConditionKind.StageClear"/> だけが使う。 </param>
        /// <param name="targetCount"> 解除に必要な値。1以上。 </param>
        /// <param name="isIncremental"> 進み具合を画面に出す段階型の場合はtrue。 </param>
        /// <param name="isHidden"> 解除するまで内容を隠す場合はtrue。 </param>
        /// <exception cref="ArgumentException"> IDが未初期化の場合、またはステージクリアの条件にステージIDが無い場合。 </exception>
        /// <exception cref="ArgumentOutOfRangeException"> <paramref name="targetCount"/> が1未満の場合。 </exception>
        public AchievementDefinition(
            AchievementId id,
            AchievementCategory category,
            string displayName,
            string conditionText,
            AchievementConditionKind conditionKind,
            int stageId,
            int targetCount,
            bool isIncremental,
            bool isHidden)
        {
            if (id.Value.Length == 0)
            {
                throw new ArgumentException("実績IDが未設定です。", nameof(id));
            }

            if (conditionKind == AchievementConditionKind.StageClear && stageId == 0)
            {
                throw new ArgumentException($"対象のステージが未設定です。実績ID: {id}", nameof(stageId));
            }

            if (targetCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(targetCount), targetCount, $"目標値は1以上にしてください。実績ID: {id}");
            }

            Id = id;
            Category = category;
            DisplayName = displayName ?? string.Empty;
            ConditionText = conditionText ?? string.Empty;
            ConditionKind = conditionKind;
            StageId = stageId;
            TargetCount = targetCount;
            IsIncremental = isIncremental;
            IsHidden = isHidden;
        }

        /// <summary> 実績ID。 </summary>
        public AchievementId Id { get; }

        /// <summary> 分類。 </summary>
        public AchievementCategory Category { get; }

        /// <summary> 実績名（日本語）。 </summary>
        public string DisplayName { get; }

        /// <summary> 解除条件の文（日本語）。 </summary>
        public string ConditionText { get; }

        /// <summary> 条件に使う値の種類。 </summary>
        public AchievementConditionKind ConditionKind { get; }

        /// <summary> 対象のステージID。ステージクリアの条件でない場合は0。 </summary>
        public int StageId { get; }

        /// <summary> 解除に必要な値。 </summary>
        public int TargetCount { get; }

        /// <summary> 進み具合を画面に出す段階型の場合はtrue。 </summary>
        public bool IsIncremental { get; }

        /// <summary> 解除するまで内容を隠す場合はtrue。 </summary>
        public bool IsHidden { get; }
    }
}
