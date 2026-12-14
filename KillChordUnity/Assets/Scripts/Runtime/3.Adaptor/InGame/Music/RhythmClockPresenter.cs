using KillChord.Runtime.Domain.InGame.Music;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Music
{
    /// <summary>
    ///     時計型のリズムUIの表示内容を作るPresenterです。
    /// </summary>
    public sealed class RhythmClockPresenter
    {
        /// <summary>
        ///     時計型のUIの状態と、今の課題の拍子を取る処理を指定して生成します。
        /// </summary>
        /// <param name="clockState"> 時計型のリズムUIの状態です。 </param>
        /// <param name="targetBeatCountProvider"> 今の課題の拍子を返す処理です。課題がない場合はnullを返します。 </param>
        public RhythmClockPresenter(RhythmClockState clockState, Func<int?> targetBeatCountProvider)
        {
            _clockState = clockState ?? throw new ArgumentNullException(nameof(clockState));
            _targetBeatCountProvider = targetBeatCountProvider
                ?? throw new ArgumentNullException(nameof(targetBeatCountProvider));
        }

        /// <summary>
        ///     今のフレームの表示内容を作ります。
        /// </summary>
        /// <returns> 時計型のUIの表示内容です。 </returns>
        public RhythmClockDto CreateDto()
        {
            if (!_clockState.IsClockMode)
            {
                return default;
            }

            float barPhase = _clockState.BarPhase;
            long barIndex = _clockState.BarIndex;
            int markCount = _targetBeatCountProvider.Invoke() ?? 0;
            if (markCount <= 0
                || !_clockState.TryGetWindow(markCount, out float startOffset, out float endOffset))
            {
                // 説明の間は目印を出さず、振り子だけを曲の拍に合わせて動かす。
                float idleSwing = RhythmClockTiming.GetSwingProgress(
                    barIndex, barPhase, IDLE_SWINGS_PER_BAR, out bool isIdleReturning);
                return new RhythmClockDto(true, barPhase, 0, 0f, 0f, false, idleSwing, isIdleReturning);
            }

            bool isInWindow = RhythmClockTiming.IsInMarkWindow(barPhase, markCount, startOffset, endOffset);
            float swing = RhythmClockTiming.GetSwingProgress(barIndex, barPhase, markCount, out bool isReturning);
            return new RhythmClockDto(true, barPhase, markCount, startOffset, endOffset, isInWindow,
                swing, isReturning);
        }

        /// <summary> 課題がない間の、1小節の振り子の半往復の回数です。曲の拍（4分音符）に合わせます。 </summary>
        private const int IDLE_SWINGS_PER_BAR = 4;

        private readonly RhythmClockState _clockState;
        private readonly Func<int?> _targetBeatCountProvider;
    }
}
