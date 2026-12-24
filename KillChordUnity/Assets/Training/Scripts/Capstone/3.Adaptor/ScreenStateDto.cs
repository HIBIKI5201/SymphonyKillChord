namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     表示する画面を ViewModel へ渡すデータ。
    /// </summary>
    public readonly ref struct ScreenStateDto
    {
        /// <summary>
        ///     受け渡す値を指定して作成する。
        /// </summary>
        /// <param name="current"> 表示する画面。 </param>
        public ScreenStateDto(ScreenKind current)
        {
            Current = current;
        }

        /// <summary> 表示する画面。 </summary>
        public ScreenKind Current { get; }
    }
}
