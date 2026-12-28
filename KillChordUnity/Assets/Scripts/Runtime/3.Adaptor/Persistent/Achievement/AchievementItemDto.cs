namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     実績画面のカード1枚分の表示内容。
    ///     <para> 一覧にして渡すため、通常の構造体にする。 </para>
    /// </summary>
    public readonly struct AchievementItemDto
    {
        /// <summary>
        ///     表示内容を初期化する。
        /// </summary>
        /// <param name="displayName"> 実績名。隠し実績の未解除時は伏せた名前。 </param>
        /// <param name="conditionText"> 解除条件。隠し実績の未解除時は伏せた文。 </param>
        /// <param name="stateText"> 解除状態の文。未解除の場合は空文字。 </param>
        /// <param name="currentCount"> 現在の値。 </param>
        /// <param name="targetCount"> 目標値。 </param>
        /// <param name="isProgressVisible"> 進み具合のバーを出す場合はtrue。 </param>
        /// <param name="isUnlocked"> 解除済みの場合はtrue。 </param>
        public AchievementItemDto(
            string displayName,
            string conditionText,
            string stateText,
            int currentCount,
            int targetCount,
            bool isProgressVisible,
            bool isUnlocked)
        {
            DisplayName = displayName;
            ConditionText = conditionText;
            StateText = stateText;
            CurrentCount = currentCount;
            TargetCount = targetCount;
            IsProgressVisible = isProgressVisible;
            IsUnlocked = isUnlocked;
        }

        /// <summary> 実績名。隠し実績の未解除時は伏せた名前。 </summary>
        public string DisplayName { get; }

        /// <summary> 解除条件。隠し実績の未解除時は伏せた文。 </summary>
        public string ConditionText { get; }

        /// <summary> 解除状態の文。未解除の場合は空文字。 </summary>
        public string StateText { get; }

        /// <summary> 現在の値。 </summary>
        public int CurrentCount { get; }

        /// <summary> 目標値。 </summary>
        public int TargetCount { get; }

        /// <summary> 進み具合のバーを出す場合はtrue。 </summary>
        public bool IsProgressVisible { get; }

        /// <summary> 解除済みの場合はtrue。 </summary>
        public bool IsUnlocked { get; }
    }
}
