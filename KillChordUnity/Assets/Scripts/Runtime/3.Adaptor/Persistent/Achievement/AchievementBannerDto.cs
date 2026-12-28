namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     解除バナー1件分の表示内容。
    ///     <para> 非同期の表示処理へ渡すため、通常の構造体にする。 </para>
    /// </summary>
    public readonly struct AchievementBannerDto
    {
        /// <summary>
        ///     表示内容を初期化する。
        /// </summary>
        /// <param name="heading"> 見出し。 </param>
        /// <param name="displayName"> 解除した実績の名前。 </param>
        public AchievementBannerDto(string heading, string displayName)
        {
            Heading = heading;
            DisplayName = displayName;
        }

        /// <summary> 見出し。 </summary>
        public string Heading { get; }

        /// <summary> 解除した実績の名前。 </summary>
        public string DisplayName { get; }
    }
}
