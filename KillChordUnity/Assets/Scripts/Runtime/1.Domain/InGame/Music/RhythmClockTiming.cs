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
