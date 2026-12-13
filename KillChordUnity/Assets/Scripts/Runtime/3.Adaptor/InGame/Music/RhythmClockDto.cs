namespace KillChord.Runtime.Adaptor.InGame.Music
{
    /// <summary>
    ///     時計型のリズムUIの1フレーム分の表示内容です。
    /// </summary>
    public readonly struct RhythmClockDto
    {
        /// <summary>
        ///     表示内容を指定して生成します。
        /// </summary>
        /// <param name="isVisible"> 時計型のUIを出す場合はtrue。 </param>
        /// <param name="barPhase"> 針の位置（小節の中の位置）です。0が真上です。 </param>
        /// <param name="markCount"> 目印の数（拍子）です。目印を出さない場合は0です。 </param>
        /// <param name="windowStartOffset"> 目印からジャスト範囲の始まりまでの差（小節単位）です。 </param>
        /// <param name="windowEndOffset"> 目印からジャスト範囲の終わりまでの差（小節単位）です。 </param>
        /// <param name="isInWindow"> 針がジャスト範囲に入っている場合はtrue。 </param>
        /// <param name="swingProgress"> メトロノームの振り子の位置です。0が左端、1が右端です。 </param>
        /// <param name="isSwingReturning"> 振り子が右端から左端へ動いている場合はtrue。 </param>
        public RhythmClockDto(bool isVisible, float barPhase, int markCount,
            float windowStartOffset, float windowEndOffset, bool isInWindow,
            float swingProgress, bool isSwingReturning)
        {
            IsVisible = isVisible;
            BarPhase = barPhase;
            MarkCount = markCount;
            WindowStartOffset = windowStartOffset;
            WindowEndOffset = windowEndOffset;
            IsInWindow = isInWindow;
            SwingProgress = swingProgress;
            IsSwingReturning = isSwingReturning;
        }

        /// <summary> 時計型のUIを出す場合はtrue。 </summary>
        public bool IsVisible { get; }

        /// <summary> 針の位置（小節の中の位置）です。0が真上で、時計回りに進みます。 </summary>
        public float BarPhase { get; }

        /// <summary> 目印の数（拍子）です。目印を出さない場合は0です。 </summary>
        public int MarkCount { get; }

        /// <summary> 目印からジャスト範囲の始まりまでの差（小節単位）です。 </summary>
        public float WindowStartOffset { get; }

        /// <summary> 目印からジャスト範囲の終わりまでの差（小節単位）です。 </summary>
        public float WindowEndOffset { get; }

        /// <summary> 針がジャスト範囲に入っている場合はtrue。 </summary>
        public bool IsInWindow { get; }

        /// <summary> メトロノームの振り子の位置です。0が左端、1が右端です。拍の頭で必ずどちらかの端に来ます。 </summary>
        public float SwingProgress { get; }

        /// <summary> 振り子が右端から左端へ動いている場合はtrue。 </summary>
        public bool IsSwingReturning { get; }
    }
}
