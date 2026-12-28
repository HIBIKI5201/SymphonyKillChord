using KillChord.Runtime.Domain.Persistent.Achievement;
using KillChord.Runtime.Utility.Identity;
using System;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.Persistent.Achievement
{
    /// <summary>
    ///     実績1件分のマスターデータ。
    /// </summary>
    [Serializable]
    public sealed class AchievementMasterEntry
    {
        /// <summary>
        ///     入力値から実績の定義を作る。
        /// </summary>
        /// <returns> 実績の定義。 </returns>
        public AchievementDefinition CreateDefinition()
        {
            return new AchievementDefinition(
                new AchievementId(_achievementId),
                _category,
                _displayName,
                _conditionText,
                _conditionKind,
                _stageId.Id,
                _targetCount,
                _isIncremental,
                _isHidden);
        }

        [SerializeField, Tooltip("実績ID。Steamworksに登録するAPI名と同じ文字列にする。公開後は変えない。")]
        private string _achievementId;
        [SerializeField, Tooltip("実績画面の絞り込みに使う分類。")]
        private AchievementCategory _category;
        [SerializeField, Tooltip("実績名。")]
        private string _displayName;
        [SerializeField, Tooltip("解除条件の文。")]
        private string _conditionText;
        [SerializeField, Tooltip("条件に使う値の種類。")]
        private AchievementConditionKind _conditionKind;
        [SerializeField, SourceDataCollection("StageAsset"), Tooltip("対象のステージ。条件がステージクリアの場合だけ使う。")]
        private DataID _stageId;
        [SerializeField, Min(1), Tooltip("解除に必要な値。")]
        private int _targetCount = 1;
        [SerializeField, Tooltip("進み具合のバーを出す段階型の場合はオンにする。")]
        private bool _isIncremental;
        [SerializeField, Tooltip("解除するまで名前と条件を伏せる場合はオンにする。")]
        private bool _isHidden;
    }
}
