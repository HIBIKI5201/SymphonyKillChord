namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     1つのシーンの中で切り替える画面の種類。
    /// </summary>
    public enum ScreenKind
    {
        /// <summary> タイトル画面。 </summary>
        Title = 0,

        /// <summary> 戦闘画面。 </summary>
        InGame = 1,

        /// <summary> 勝利の画面。 </summary>
        Victory = 2,
    }
}
