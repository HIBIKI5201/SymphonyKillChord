namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     画面の切り替えの要求を伝えるデータ。
    /// </summary>
    public readonly ref struct ScreenTransitionRequestDto
    {
        /// <summary>
        ///     受け渡す値を指定して作成する。
        /// </summary>
        /// <param name="next"> 次に表示する画面。 </param>
        public ScreenTransitionRequestDto(ScreenKind next)
        {
            Next = next;
        }

        /// <summary> 次に表示する画面。 </summary>
        public ScreenKind Next { get; }
    }
}
