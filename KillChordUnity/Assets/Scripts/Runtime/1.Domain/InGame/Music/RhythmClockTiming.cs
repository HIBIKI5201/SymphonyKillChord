using System;

namespace KillChord.Runtime.Domain.InGame.Music
{
    /// <summary>
    ///     音楽の小節に合わせて針が回る時計型のリズムUIで使う、小節の位置と目印の判定を計算します。
    ///     <para> 直前の入力からの間隔ではなく、曲の小節の頭からの位置で判定します。 </para>
    /// </summary>
    public static class RhythmClockTiming
    {
        /// <summary>
        ///     曲の拍の位置から、今の小節の中の位置を求めます。
        /// </summary>
        /// <param name="accurateBeat"> 曲の先頭の小節の頭から数えた拍の位置です。 </param>
        /// <param name="beatsPerBar"> 1小節の拍数です。 </param>
        /// <returns> 0以上1未満の小節の中の位置です。0が小節の頭です。 </returns>
        public static float GetBarPhase(double accurateBeat, double beatsPerBar)
        {
            if (beatsPerBar <= 0d || double.IsNaN(accurateBeat) || double.IsInfinity(accurateBeat))
            {
                return 0f;
            }

            double bars = accurateBeat / beatsPerBar;
            double phase = bars - Math.Floor(bars);
            return phase >= 1d ? 0f : (float)phase;
        }

        /// <summary>
        ///     曲の拍の位置から、曲の先頭から数えて何小節目かを求めます。
        /// </summary>
        /// <param name="accurateBeat"> 曲の先頭の小節の頭から数えた拍の位置です。 </param>
        /// <param name="beatsPerBar"> 1小節の拍数です。 </param>
        /// <returns> 0から数えた小節の番号です。求められない場合は0です。 </returns>
        public static long GetBarIndex(double accurateBeat, double beatsPerBar)
        {
            if (beatsPerBar <= 0d || double.IsNaN(accurateBeat) || double.IsInfinity(accurateBeat))
            {
                return 0L;
            }

            return (long)Math.Floor(accurateBeat / beatsPerBar);
        }

        /// <summary>
        ///     メトロノームの振り子が、端から端までのどこにいるかを求めます。
        ///     <para>
        ///         1小節を拍子の数で等分した1拍ごとに、端から反対の端まで半往復します。
        ///         曲の先頭から数えた半往復の回数で向きを決めるので、小節をまたいでも途切れません（絶対位相）。
        ///         偶数回目は左端から右端へ、奇数回目は右端から左端へ動き、拍の頭で必ずどちらかの端に来ます。
        ///     </para>
        /// </summary>
        /// <param name="barIndex"> 曲の先頭から数えた小節の番号です。 </param>
        /// <param name="barPhase"> 0以上1未満の小節の中の位置です。 </param>
        /// <param name="swingsPerBar"> 1小節の半往復の回数（拍子）です。 </param>
        /// <param name="isReturning"> 右端から左端へ動いている場合はtrue。 </param>
        /// <returns> 0が左端、1が右端の位置です。 </returns>
        public static float GetSwingProgress(long barIndex, float barPhase, int swingsPerBar, out bool isReturning)
        {
            if (swingsPerBar <= 0)
            {
                isReturning = false;
                return 0f;
            }

            double swings = (double)barPhase * swingsPerBar;
            double swingInBar = Math.Floor(swings);
            float progressInSwing = (float)(swings - swingInBar);
            long swingIndex = barIndex * swingsPerBar + (long)swingInBar;
            isReturning = (swingIndex & 1L) == 1L;
            return isReturning ? 1f - progressInSwing : progressInSwing;
        }

        /// <summary>
        ///     小節の中の位置が、目印の判定範囲の中にあるか判定します。
        ///     <para> 目印は小節を等分した位置（小節の頭を含む）に置きます。 </para>
        /// </summary>
        /// <param name="barPhase"> 0以上1未満の小節の中の位置です。 </param>
        /// <param name="markCount"> 1小節に置く目印の数です。 </param>
        /// <param name="windowStartOffset"> 目印から判定範囲の始まりまでの差（小節単位、目印より前は負）です。 </param>
        /// <param name="windowEndOffset"> 目印から判定範囲の終わりまでの差（小節単位）です。 </param>
        /// <returns> 判定範囲の中にある場合はtrue。 </returns>
        public static bool IsInMarkWindow(float barPhase, int markCount, float windowStartOffset, float windowEndOffset)
        {
            if (markCount <= 0 || windowEndOffset < windowStartOffset)
            {
                return false;
            }

            float spacing = 1f / markCount;
            float offset = GetOffsetFromNearestMark(barPhase, spacing);
            return offset >= windowStartOffset && offset <= windowEndOffset;
        }

        private const float HALF = 0.5f;

        /// <summary>
        ///     一番近い目印からの差を求めます。目印より前なら負、後なら正です。
        /// </summary>
        /// <param name="barPhase"> 0以上1未満の小節の中の位置です。 </param>
        /// <param name="spacing"> 目印どうしの間隔（小節単位）です。 </param>
        /// <returns> 一番近い目印からの差（小節単位）です。 </returns>
        private static float GetOffsetFromNearestMark(float barPhase, float spacing)
        {
            float offset = barPhase % spacing;
            if (offset < 0f)
            {
                offset += spacing;
            }

            return offset > spacing * HALF ? offset - spacing : offset;
        }
    }
}
