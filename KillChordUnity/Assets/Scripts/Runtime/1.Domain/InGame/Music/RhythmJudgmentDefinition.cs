using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Domain.InGame.Music
{
    /// <summary>
    ///     リズム判定の定義（判定範囲の集合）を保持するクラス。
    /// </summary>
    public class RhythmJudgmentDefinition
    {
        /// <summary>
        ///     新しい定義を生成する。
        /// </summary>
        /// <param name="judgmentRanges"> 判定範囲のリスト。 </param>
        public RhythmJudgmentDefinition(IReadOnlyList<RhythmJudgmentRange> judgmentRanges)
        {
            if (judgmentRanges == null)
            {
                throw new ArgumentNullException(nameof(judgmentRanges));
            }

            _judgmentRanges = judgmentRanges;
            _justHalfWidthBarCount = CalculateJustHalfWidth(judgmentRanges);
        }

        /// <summary> 判定範囲のリスト。 </summary>
        public IReadOnlyList<RhythmJudgmentRange> JudgmentRanges => _judgmentRanges;

        /// <summary> ジャスト範囲の中心から端までの小節数。拍種によって違うときは最も狭いもの。範囲が無ければ0。 </summary>
        public float JustHalfWidthBarCount => _justHalfWidthBarCount;

        /// <summary> 入力タイムアウトとゲージ全長の小節数。 </summary>
        public float TimeoutBarCount => TIMEOUT_BAR_COUNT;

        /// <summary> 入力タイムアウトとゲージ全長が共有する小節数。 </summary>
        public const float TIMEOUT_BAR_COUNT = 2f;

        /// <summary>
        ///     クランプ前の小節進捗からジャスト範囲と対応する拍種を解決する。
        /// </summary>
        /// <param name="barProgress"> 直前の入力からの小節進捗。 </param>
        /// <param name="beatType"> ジャストが成立した拍種。 </param>
        /// <returns> ジャスト範囲内の場合はtrue。 </returns>
        public bool TryResolveJustBeatType(float barProgress, out BeatType beatType)
        {
            for (int i = 0; i < _judgmentRanges.Count; i++)
            {
                RhythmJudgmentRange range = _judgmentRanges[i];
                if (range.ContainsJustTiming(barProgress))
                {
                    beatType = range.BeatType;
                    return true;
                }
            }

            beatType = default;
            return false;
        }

        /// <summary>
        ///     クランプ前の小節進捗がジャスト範囲に入るとき、その範囲の中心を取得する。
        /// </summary>
        /// <param name="barProgress"> 直前の入力からの小節進捗。 </param>
        /// <param name="centerBarProgress"> ジャスト範囲の中心の小節進捗。 </param>
        /// <returns> ジャスト範囲内の場合はtrue。 </returns>
        public bool TryResolveJustCenter(float barProgress, out double centerBarProgress)
        {
            for (int i = 0; i < _judgmentRanges.Count; i++)
            {
                RhythmJudgmentRange range = _judgmentRanges[i];
                if (range.ContainsJustTiming(barProgress))
                {
                    centerBarProgress = ((double)range.JustStartNormalized + range.JustEndNormalized) * 0.5d;
                    return true;
                }
            }

            centerBarProgress = 0d;
            return false;
        }

        /// <summary>
        ///     正規化された小節進捗から拍の種類を解決する。
        /// </summary>
        /// <param name="normalizedBarProgress"> 0〜1に正規化された小節進捗。 </param>
        /// <param name="beatType"> 解決した拍の種類。 </param>
        /// <returns> 対応する判定範囲が存在する場合はtrue。 </returns>
        public bool TryResolveBeatType(float normalizedBarProgress, out BeatType beatType)
        {
            for (int i = 0; i < _judgmentRanges.Count; i++)
            {
                RhythmJudgmentRange judgmentRange = _judgmentRanges[i];
                if (judgmentRange.Contains(normalizedBarProgress))
                {
                    beatType = judgmentRange.BeatType;
                    return true;
                }
            }

            beatType = default;
            return false;
        }

        private readonly IReadOnlyList<RhythmJudgmentRange> _judgmentRanges;
        private readonly float _justHalfWidthBarCount;

        /// <summary>
        ///     ジャスト範囲の中心から端までの小節数のうち、最も狭いものを求める。
        /// </summary>
        /// <param name="judgmentRanges"> 判定範囲のリスト。 </param>
        /// <returns> 最も狭いジャスト範囲の半分の小節数。範囲が無ければ0。 </returns>
        private static float CalculateJustHalfWidth(IReadOnlyList<RhythmJudgmentRange> judgmentRanges)
        {
            float narrowestWidth = float.MaxValue;
            for (int i = 0; i < judgmentRanges.Count; i++)
            {
                RhythmJudgmentRange range = judgmentRanges[i];
                narrowestWidth = Math.Min(narrowestWidth, range.JustEndNormalized - range.JustStartNormalized);
            }

            return judgmentRanges.Count > 0 ? narrowestWidth * 0.5f : 0f;
        }
    }
}
