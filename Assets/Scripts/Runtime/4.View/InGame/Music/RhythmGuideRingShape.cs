namespace KillChord.Runtime.View.InGame.Music
{
    /// <summary>
    ///     リング型のリズムガイドの形です。試遊でリズムUIの見た目を見比べるために使います。
    /// </summary>
    public enum RhythmGuideRingShape
    {
        /// <summary> 旧リズムUIのリングを大きくし、画面の中央に置く。 </summary>
        LargeCircle = 0,

        /// <summary> 画面全体の外周に沿って置く。 </summary>
        ScreenEdge = 1,
        /// <summary> 画面の外周に沿って、上の辺の中央から左右に分かれて進み、下の辺の中央で合流する。 </summary>
        HalfScreenEdge = 2,
    }
}
