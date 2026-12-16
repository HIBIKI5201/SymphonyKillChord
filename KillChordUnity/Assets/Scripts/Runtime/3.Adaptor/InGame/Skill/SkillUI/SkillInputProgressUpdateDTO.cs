using UnityEngine;

namespace KillChord.Runtime.Adaptor.InGame.Skill.SkillUI
{
    /// <summary>
    ///     入力進捗を更新するための情報を保持するDTO。
    /// </summary>
    public readonly ref struct SkillInputProgressUpdateDTO
    {
        /// <summary>
        ///     入力進捗の更新内容を生成する。
        /// </summary>
        /// <param name="patternMatchCount"> マッチしている入力拍子数です。 </param>
        /// <param name="currentTimestamp"> 更新当時の時間です。 </param>
        /// <param name="skillReadyTimestamp"> クールダウン終了時間です。 </param>
        /// <param name="skillTriggeredFlg"> スキル発動したかです。 </param>
        /// <param name="justStepMask"> Justで入力した拍のビットです。i番目のビットがi拍目です。 </param>
        /// <param name="justBonusEffectRate"> Justボーナスによる効果の割合です。Justボーナスを使わない場合は負の値です。 </param>
        public SkillInputProgressUpdateDTO(
            int patternMatchCount,
            float currentTimestamp,
            float skillReadyTimestamp,
            bool skillTriggeredFlg,
            int justStepMask = 0,
            float justBonusEffectRate = NO_JUST_BONUS)
        {
            PatternMatchCount = patternMatchCount;
            CurrentTimestamp = currentTimestamp;
            SkillReadyTimestamp = skillReadyTimestamp;
            SkillTriggeredFlg = skillTriggeredFlg;
            JustStepMask = justStepMask;
            JustBonusEffectRate = justBonusEffectRate;
        }

        /// <summary> Justボーナスを使わないことを表す効果の割合です。 </summary>
        public const float NO_JUST_BONUS = -1f;
        
        /// <summary> マッチしている入力拍子数 </summary>
        public readonly int PatternMatchCount;
        /// <summary> 更新当時の時間 </summary>
        public readonly float CurrentTimestamp;
        /// <summary> クールダウン終了時間 </summary>
        public readonly float SkillReadyTimestamp;
        /// <summary> スキル発動したか </summary>
        public readonly bool SkillTriggeredFlg;
        /// <summary> Justで入力した拍のビット。i番目のビットがi拍目。 </summary>
        public readonly int JustStepMask;
        /// <summary> Justボーナスによる効果の割合（1で100%）。Justボーナスを使わない場合は負の値。 </summary>
        public readonly float JustBonusEffectRate;

        /// <summary> Justボーナスの効果の割合を表示するかどうか。 </summary>
        public bool HasJustBonus => JustBonusEffectRate >= 0f;

        /// <summary>
        ///     指定した拍をJustで入力したかを返す。
        /// </summary>
        /// <param name="stepIndex"> 拍の番号です。 </param>
        /// <returns> Justで入力した場合はtrue。 </returns>
        public bool IsJustStep(int stepIndex)
        {
            return stepIndex >= 0 && stepIndex < MAX_STEP_COUNT && (JustStepMask & (1 << stepIndex)) != 0;
        }

        /// <summary> Justを記録できる拍の数の上限です。 </summary>
        public const int MAX_STEP_COUNT = 31;
    }
}
