using System;

namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績1件の進み具合を保持するEntity。
    ///     <para> 値は減らず、一度解除した実績は取り消されない。 </para>
    /// </summary>
    public sealed class AchievementProgressEntity
    {
        /// <summary>
        ///     保存されていた進み具合から初期化する。
        /// </summary>
        /// <param name="definition"> 実績の定義。 </param>
        /// <param name="currentCount"> 保存されていた値。負の値は0として扱う。 </param>
        /// <param name="isUnlocked"> 解除済みの場合はtrue。 </param>
        /// <param name="isSyncedToPlatform"> 解除をプラットフォームへ送信済みの場合はtrue。 </param>
        /// <exception cref="ArgumentNullException"> <paramref name="definition"/> がnullの場合。 </exception>
        public AchievementProgressEntity(
            AchievementDefinition definition,
            int currentCount = 0,
            bool isUnlocked = false,
            bool isSyncedToPlatform = false)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _currentCount = Math.Clamp(currentCount, 0, definition.TargetCount);
            _isUnlocked = isUnlocked;
            _isSyncedToPlatform = isUnlocked && isSyncedToPlatform;
        }

        /// <summary> 実績の定義。 </summary>
        public AchievementDefinition Definition { get; }

        /// <summary> 現在の値。解除済みの場合は目標値。 </summary>
        public int CurrentCount => _isUnlocked ? Definition.TargetCount : _currentCount;

        /// <summary> 解除済みの場合はtrue。 </summary>
        public bool IsUnlocked => _isUnlocked;

        /// <summary> 解除をプラットフォームへ送信済みの場合はtrue。 </summary>
        public bool IsSyncedToPlatform => _isSyncedToPlatform;

        /// <summary>
        ///     これまでの最大値として値を記録し、目標値に届いていれば解除する。
        /// </summary>
        /// <param name="value"> 記録する値。 </param>
        /// <returns> 記録した結果。 </returns>
        public AchievementRecordResult RecordValue(int value)
        {
            if (_isUnlocked)
            {
                return AchievementRecordResult.Unchanged;
            }

            int nextCount = Math.Clamp(Math.Max(value, _currentCount), 0, Definition.TargetCount);
            bool isProgressed = nextCount != _currentCount;
            _currentCount = nextCount;
            if (_currentCount < Definition.TargetCount)
            {
                return isProgressed ? AchievementRecordResult.Progressed : AchievementRecordResult.Unchanged;
            }

            _isUnlocked = true;
            return AchievementRecordResult.Unlocked;
        }

        /// <summary>
        ///     累計の値へ足し、目標値に届いていれば解除する。
        /// </summary>
        /// <param name="amount"> 足す値。1以上。 </param>
        /// <returns> 記録した結果。 </returns>
        /// <exception cref="ArgumentOutOfRangeException"> <paramref name="amount"/> が1未満の場合。 </exception>
        public AchievementRecordResult AddCount(int amount)
        {
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "足す値は1以上にしてください。");
            }

            // 残りより大きい値を足しても桁あふれしないよう、残りの分までに収める。
            int remaining = Definition.TargetCount - _currentCount;
            return RecordValue(_currentCount + Math.Min(amount, remaining));
        }

        /// <summary>
        ///     解除をプラットフォームへ送信済みにする。
        /// </summary>
        /// <returns> 状態が変わった場合はtrue。未解除または送信済みの場合はfalse。 </returns>
        public bool MarkSynced()
        {
            if (!_isUnlocked || _isSyncedToPlatform)
            {
                return false;
            }

            _isSyncedToPlatform = true;
            return true;
        }

        private int _currentCount;
        private bool _isUnlocked;
        private bool _isSyncedToPlatform;
    }
}
