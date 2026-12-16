using KillChord.Runtime.Utility.Constant;
using System;

namespace KillChord.Runtime.Domain.InGame.Music
{
    /// <summary>
    ///     音楽の実行タイミングを計算する静的クラス。
    /// </summary>
    public static class MusicTimingCalculator
    {
        /// <summary>
        ///     実行時間を計算する。
        /// </summary>
        /// <param name="rhythmDefinition"> リズム定義。 </param>
        /// <param name="executeRequestTiming"> 実行要求タイミング。 </param>
        /// <param name="accurateBeat"> 現在の正確な拍。 </param>
        /// <returns> 計算された実行時間。 </returns>
        public static double CalculateExecutionTime(
            RhythmDefinition rhythmDefinition,
            ExecuteRequestTiming executeRequestTiming,
            double accurateBeat)
        {
            if (executeRequestTiming.Beat.Signature <= 0d
                || executeRequestTiming.Beat.Count <= 0d
                || executeRequestTiming.Beat.Count > executeRequestTiming.Beat.Signature)
            {
                throw new ArgumentOutOfRangeException(nameof(executeRequestTiming));
            }

            double currentBar = Math.Floor(accurateBeat / MusicConstants.STANDARD_BEATS_PER_BAR);
            double targetBar = currentBar + executeRequestTiming.BarFlag;
            double targetBarStartTime = rhythmDefinition.BeatOffsetSeconds + targetBar * rhythmDefinition.BarLength;
            double offsetInBar = rhythmDefinition.BarLength / executeRequestTiming.Beat.Signature * (executeRequestTiming.Beat.Count - 1d);

            return targetBarStartTime + offsetInBar;
        }

        /// <summary>
        ///     予約済みの実行時刻へ向かう進捗を、指定した長さの区間で線形に計算する。
        ///     小節位相ではなく絶対時刻を基準とするため、実行時刻が何小節先であっても
        ///     0から1への遷移は必ず1回だけとなる。
        /// </summary>
        /// <param name="remainingSeconds"> 実行時刻までの残り時間（秒）。 </param>
        /// <param name="leadSeconds"> 0から1へ変化させる区間の長さ（秒）。 </param>
        /// <returns>
        ///     0〜1の値。区間に入る前は0で、実行時刻に向かって1へ近づく。
        ///     実行時刻を過ぎた後は1のままとなるため、予約の有無は呼び出し側で判定する。
        /// </returns>
        public static float CalculateNormalizedApproach(double remainingSeconds, double leadSeconds)
        {
            if (double.IsNaN(remainingSeconds)
                || double.IsInfinity(remainingSeconds)
                || double.IsNaN(leadSeconds)
                || double.IsInfinity(leadSeconds)
                || leadSeconds <= 0d)
            {
                return 0f;
            }

            double phase = FULL_PHASE - remainingSeconds / leadSeconds;
            if (phase <= 0d)
            {
                return 0f;
            }

            return phase >= FULL_PHASE ? (float)FULL_PHASE : (float)phase;
        }

        /// <summary>
        ///     ターゲット拍から指定量だけ遡った予告タイミングを求める。
        ///     遡った結果が小節の頭を跨ぐ場合は、小節フラグを繰り下げて前の小節へ割り当てる。
        /// </summary>
        /// <param name="musicSpec"> 基準となるタイミング。 </param>
        /// <param name="leadCount"> 遡る量。拍子と同じ単位で指定する。 </param>
        /// <param name="leadSpec"> 算出された予告タイミング。 </param>
        /// <returns> 予約可能なタイミングを算出できた場合はtrue。 </returns>
        public static bool TryCreateLeadTiming(in MusicSyncSpec musicSpec, double leadCount, out MusicSyncSpec leadSpec)
        {
            leadSpec = default;

            // 拍子が不正な場合は遡り量を決められない。
            if (musicSpec.TimeSignature <= 0d
                || double.IsNaN(musicSpec.TimeSignature)
                || double.IsInfinity(musicSpec.TimeSignature)
                || double.IsNaN(musicSpec.TargetBeat)
                || double.IsInfinity(musicSpec.TargetBeat)
                || double.IsNaN(leadCount)
                || double.IsInfinity(leadCount))
            {
                return false;
            }

            double targetBeat = musicSpec.TargetBeat - leadCount;
            int barFlag = musicSpec.BarFlag;

            // 1拍目より前にある間は、拍子1小節分だけ戻して前の小節へ送る。
            int barsBack = (int)Math.Ceiling((FIRST_BEAT - targetBeat) / musicSpec.TimeSignature);
            if (barsBack > 0)
            {
                targetBeat += barsBack * musicSpec.TimeSignature;
                barFlag -= barsBack;
            }

            // 現在の小節より前や、拍子の範囲外へはみ出す場合は予約できない。
            if (barFlag < 0 || targetBeat < FIRST_BEAT || targetBeat > musicSpec.TimeSignature)
            {
                return false;
            }

            leadSpec = new MusicSyncSpec((byte)barFlag, musicSpec.TimeSignature, targetBeat);
            return true;
        }

        /// <summary>
        ///     再生時間を、曲の1小節を8分割・6分割したタイミングのうち最も近いものへスナップする。
        ///     小節の頭は音源先頭から最初の小節頭までのオフセットを基準にする。
        /// </summary>
        /// <param name="rhythmDefinition"> リズム定義。 </param>
        /// <param name="playTimeSeconds"> 入力した音源の再生時間（秒）。 </param>
        /// <returns> スナップ後の再生時間（秒）。0未満にはしない。 </returns>
        public static double QuantizePlayTime(RhythmDefinition rhythmDefinition, double playTimeSeconds)
        {
            if (rhythmDefinition.BarLength <= 0d
                || double.IsNaN(playTimeSeconds)
                || double.IsInfinity(playTimeSeconds))
            {
                return playTimeSeconds;
            }

            double barPosition = (playTimeSeconds - rhythmDefinition.BeatOffsetSeconds) / rhythmDefinition.BarLength;
            double nearestBarPosition = barPosition;
            double nearestDistance = double.MaxValue;

            // 分割ごとに最も近い格子点を求め、全分割の中で最も近いものを採用する。
            for (int i = 0; i < QUANTIZE_BAR_DIVISIONS.Length; i++)
            {
                double division = QUANTIZE_BAR_DIVISIONS[i];
                double candidate = Math.Round(barPosition * division, MidpointRounding.AwayFromZero) / division;
                double distance = Math.Abs(candidate - barPosition);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestBarPosition = candidate;
                }
            }

            double quantizedPlayTime = rhythmDefinition.BeatOffsetSeconds + nearestBarPosition * rhythmDefinition.BarLength;
            return quantizedPlayTime > 0d ? quantizedPlayTime : 0d;
        }

        /// <summary>
        ///     押した時刻と揃えた位置のずれのうち、次のゲージの始まりへ引き継ぐ秒数を求める。
        ///     いつも同じだけ早く（遅く）押す癖を半分だけ引き継ぎ、間隔が合っていれば次もジャストになりやすくする。
        ///     大きく外した入力は癖ではなく押し間違いとみなし、次の入力へ影響させない。
        /// </summary>
        /// <param name="errorSeconds"> 押した時刻から揃えた位置を引いたずれ（秒）。早く押したときは負。 </param>
        /// <param name="justHalfWidthSeconds"> ジャスト範囲の中心から端までの秒数。 </param>
        /// <returns> 引き継ぐ秒数。絶対値はジャスト範囲の半分より小さい。 </returns>
        public static double CalculateCarriedErrorSeconds(double errorSeconds, double justHalfWidthSeconds)
        {
            // 引き継ぐ量がジャスト範囲の半分以上になると、次に拍の真上で押しても外れてしまう。
            double carriedSeconds = errorSeconds * CARRIED_ERROR_RATIO;
            return Math.Abs(carriedSeconds) < justHalfWidthSeconds ? carriedSeconds : 0d;
        }

        /// <summary>
        ///     ジャスト回避でリズムタイムアウトまでの猶予を戻すときの、新しいゲージ基準の時刻を求める。
        ///     基準から1小節以上たっていれば、経過した小節数だけ基準を進め、経過を1小節未満へ戻す。
        ///     小節単位で進めるため、拍の位相（拍種の判定）は変わらない。
        /// </summary>
        /// <param name="gaugeStartPlayTime"> 今のゲージ基準の時刻（秒）。 </param>
        /// <param name="currentPlayTime"> 現在の再生時刻（秒）。 </param>
        /// <param name="barLength"> 1小節の長さ（秒）。 </param>
        /// <returns> 新しいゲージ基準の時刻（秒）。1小節未満なら元の基準のまま。 </returns>
        public static double CalculateRefreshedGaugeStartTime(
            double gaugeStartPlayTime,
            double currentPlayTime,
            double barLength)
        {
            if (barLength <= 0d
                || double.IsNaN(barLength)
                || double.IsInfinity(barLength)
                || double.IsNaN(gaugeStartPlayTime)
                || double.IsNaN(currentPlayTime))
            {
                return gaugeStartPlayTime;
            }

            double elapsedBarCount = Math.Floor((currentPlayTime - gaugeStartPlayTime) / barLength);
            return elapsedBarCount >= 1d
                ? gaugeStartPlayTime + elapsedBarCount * barLength
                : gaugeStartPlayTime;
        }

        /// <summary> ジャスト間位相の全体長。 </summary>
        private const double FULL_PHASE = 1d;
        /// <summary> 小節内の最初の拍。 </summary>
        private const double FIRST_BEAT = 1d;
        /// <summary> 押した時刻のずれのうち、次のゲージの始まりへ引き継ぐ割合。 </summary>
        private const double CARRIED_ERROR_RATIO = 0.5d;
        /// <summary> クオンタイズに使う1小節の分割数。8拍子と6拍子のタイミングへ合わせる。 </summary>
        private static readonly double[] QUANTIZE_BAR_DIVISIONS = { 8d, 6d };
    }
}
