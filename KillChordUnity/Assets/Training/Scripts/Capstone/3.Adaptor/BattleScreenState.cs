namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     今どの画面を表示しているかを持つ。
    /// </summary>
    public sealed class BattleScreenState
    {
        /// <summary> 表示している画面。 </summary>
        public ScreenKind Current => _current;

        /// <summary>
        ///     表示する画面を変える。
        /// </summary>
        /// <param name="next"> 次の画面。 </param>
        public void ChangeTo(ScreenKind next)
        {
            _current = next;
        }

        private ScreenKind _current = ScreenKind.Title;
    }
}
