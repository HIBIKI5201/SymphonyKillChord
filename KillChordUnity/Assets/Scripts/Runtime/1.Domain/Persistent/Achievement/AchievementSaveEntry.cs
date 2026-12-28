using System;
using UnityEngine;

namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績1件分の保存データ。
    /// </summary>
    [Serializable]
    public sealed class AchievementSaveEntry
    {
        /// <summary>
        ///     実績IDを指定して、未達成の保存データを作る。
        /// </summary>
        /// <param name="achievementId"> 実績IDの文字列。 </param>
        public AchievementSaveEntry(string achievementId)
        {
            _achievementId = achievementId;
        }

        /// <summary> 実績IDの文字列。 </summary>
        public string AchievementId => _achievementId;

        /// <summary> 現在の値。 </summary>
        public int CurrentCount => _currentCount;

        /// <summary> 解除済みの場合はtrue。 </summary>
        public bool IsUnlocked => _isUnlocked;

        /// <summary> 解除をプラットフォームへ送信済みの場合はtrue。 </summary>
        public bool IsSyncedToPlatform => _isSyncedToPlatform;

        /// <summary>
        ///     進み具合を書き換える。
        /// </summary>
        /// <param name="currentCount"> 現在の値。 </param>
        /// <param name="isUnlocked"> 解除済みの場合はtrue。 </param>
        /// <param name="isSyncedToPlatform"> 解除をプラットフォームへ送信済みの場合はtrue。 </param>
        internal void Set(int currentCount, bool isUnlocked, bool isSyncedToPlatform)
        {
            _currentCount = currentCount;
            _isUnlocked = isUnlocked;
            _isSyncedToPlatform = isSyncedToPlatform;
        }

        [SerializeField, Tooltip("実績ID。")] private string _achievementId;
        [SerializeField, Tooltip("現在の値。")] private int _currentCount;
        [SerializeField, Tooltip("解除済みか。")] private bool _isUnlocked;
        [SerializeField, Tooltip("解除をプラットフォームへ送信済みか。")] private bool _isSyncedToPlatform;
    }
}
