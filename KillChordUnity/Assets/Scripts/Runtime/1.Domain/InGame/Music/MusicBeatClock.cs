using System;

namespace KillChord.Runtime.Domain.InGame.Music
{
    /// <summary>
    ///     CRI のビート同期情報（小節・拍・拍の進捗）から、曲の頭からの通しの拍数を求める。
    ///     ループで小節番号が0に戻っても通しの拍数は増え続け、拍の進捗が更新されないフレームは
    ///     BPMから短い時間だけ先読みし、拍数が戻らないようにする。
    /// </summary>
    public sealed class MusicBeatClock
    {
        /// <summary> 一度でも位置を求めていればtrue。 </summary>
        public bool HasPosition => _hasPosition;

        /// <summary> 曲の頭からの通しの拍数。 </summary>
        public double TotalBeats => _totalBeats;

        /// <summary>
        ///     ビート同期情報を受け取り、通しの拍数を更新する。
        /// </summary>
        /// <param name="barCount"> CRI の小節数。ループで0に戻る。 </param>
        /// <param name="beatCount"> 小節内の拍数。 </param>
        /// <param name="beatProgress"> 拍の進捗（0〜1）。 </param>
        /// <param name="numBeats"> 1小節の拍数。 </param>
        /// <param name="bpm"> 今のBPM。 </param>
        /// <param name="elapsedRealSeconds"> 前回の更新から経過した実時間の秒数。 </param>
        /// <returns> 位置を求められた場合はtrue。情報が不正なら何もせずfalse。 </returns>
        public bool Update(
            int barCount,
            int beatCount,
            float beatProgress,
            int numBeats,
            double bpm,
            double elapsedRealSeconds)
        {
            if (numBeats <= 0
                || barCount < 0
                || beatCount < 0
                || bpm <= 0d
                || double.IsNaN(bpm)
                || double.IsInfinity(bpm)
                || float.IsNaN(beatProgress))
            {
                return false;
            }

            // ループで曲の頭に戻ると小節数が0に戻るため、戻る前の小節数を足して通しの小節数にする。
            if (_hasPosition && barCount < _lastBarCount)
            {
                _loopBarOffset += _lastBarCount + 1L;
            }

            _lastBarCount = barCount;
            double progress = Math.Clamp(beatProgress, 0f, 1f);
            double rawBeats = (_loopBarOffset + barCount) * (double)numBeats + beatCount + progress;

            if (!_hasPosition || rawBeats != _lastRawBeats)
            {
                _lastRawBeats = rawBeats;
                _secondsSinceRawChange = 0d;
            }
            else if (elapsedRealSeconds > 0d && !double.IsNaN(elapsedRealSeconds) && !double.IsInfinity(elapsedRealSeconds))
            {
                _secondsSinceRawChange += elapsedRealSeconds;
            }

            // 拍の進捗が更新されないフレームは、止まっている（ポーズ中など）可能性もあるため、短い時間だけ先読みする。
            double extrapolatedSeconds = Math.Min(_secondsSinceRawChange, MAX_EXTRAPOLATION_SECONDS);
            double estimatedBeats = rawBeats + extrapolatedSeconds * bpm / SECONDS_PER_MINUTE;

            if (!_hasPosition || estimatedBeats < _totalBeats - SEEK_BACKWARD_THRESHOLD_BEATS)
            {
                // 初回、または大きく戻った（頭出しなど）ときは、その位置をそのまま使う。
                _totalBeats = estimatedBeats;
            }
            else
            {
                // 先読みしすぎた分で拍数が戻らないよう、前の値より小さくしない。
                _totalBeats = Math.Max(_totalBeats, estimatedBeats);
            }

            _hasPosition = true;
            return true;
        }

        /// <summary>
        ///     曲の切り替えや停止に合わせて、位置を破棄する。
        /// </summary>
        public void Reset()
        {
            _hasPosition = false;
            _totalBeats = 0d;
            _lastRawBeats = 0d;
            _lastBarCount = 0;
            _loopBarOffset = 0L;
            _secondsSinceRawChange = 0d;
        }

        /// <summary> 拍の進捗が更新されないときに先読みする最大の秒数。止まっているときに進みすぎないよう短くする。 </summary>
        private const double MAX_EXTRAPOLATION_SECONDS = 0.05d;

        /// <summary> この拍数より大きく戻ったときは、頭出しとみなして戻った位置を使う。 </summary>
        private const double SEEK_BACKWARD_THRESHOLD_BEATS = 1d;

        /// <summary> 1分の秒数。 </summary>
        private const double SECONDS_PER_MINUTE = 60d;

        private bool _hasPosition;
        private double _totalBeats;
        private double _lastRawBeats;
        private int _lastBarCount;
        private long _loopBarOffset;
        private double _secondsSinceRawChange;
    }
}
