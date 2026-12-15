using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Utility.Constant;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Music
{
    /// <summary>
    ///     時計型のリズムUIを出しているかと、曲の小節に合わせた判定を持つStateです。
    ///     <para>
    ///         時計型のUIで課題を出している間は、直前の入力からの間隔ではなく、
    ///         曲の小節の中の位置が、目印の成功範囲とジャスト範囲に入っているかで攻撃を判定します。
    ///     </para>
    /// </summary>
    public sealed class RhythmClockState
    {
        /// <summary>
        ///     音楽の同期状態と判定範囲を指定して生成します。
        /// </summary>
        /// <param name="musicSyncState"> 曲の拍の位置を持つ音楽の同期状態です。 </param>
        /// <param name="judgmentDefinition"> 拍子ごとのジャスト範囲を持つ判定の定義です。 </param>
        public RhythmClockState(MusicSyncState musicSyncState, RhythmJudgmentDefinition judgmentDefinition)
        {
            _musicSyncState = musicSyncState ?? throw new ArgumentNullException(nameof(musicSyncState));
            _judgmentDefinition = judgmentDefinition ?? throw new ArgumentNullException(nameof(judgmentDefinition));
        }

        /// <summary> 時計型のUIを出すかが変わったときに通知します。引数は時計型のUIを出す場合はtrueです。 </summary>
        public event Action<bool> OnClockModeChanged;

        /// <summary> 時計型のUIを出してリズムゲージを隠している場合はtrue。 </summary>
        public bool IsClockMode { get; private set; }

        /// <summary> 今の小節の中の位置です。0が小節の頭で、1に近づくほど小節の終わりです。 </summary>
        public float BarPhase => RhythmClockTiming.GetBarPhase(
            _musicSyncState.AccurateBeat, MusicConstants.STANDARD_BEATS_PER_BAR);

        /// <summary> 曲の先頭から数えて何小節目かです。0から数えます。 </summary>
        public long BarIndex => RhythmClockTiming.GetBarIndex(
            _musicSyncState.AccurateBeat, MusicConstants.STANDARD_BEATS_PER_BAR);

        /// <summary>
        ///     時計型のUIを出すかを切り替えます。
        /// </summary>
        /// <param name="isClockMode"> 時計型のUIを出してリズムゲージを隠す場合はtrue。 </param>
        public void SetClockMode(bool isClockMode)
        {
            if (IsClockMode == isClockMode)
            {
                return;
            }

            IsClockMode = isClockMode;
            OnClockModeChanged?.Invoke(isClockMode);
        }

        /// <summary>
        ///     拍子の目印から見た成功範囲を取得します。リズムUIに描く範囲です。
        ///     <para>
        ///         基準の拍子（8拍子）の、間隔で判定するときのジャスト範囲と同じ幅を、目印を中心に前後へ取ります。
        ///         振り子は1拍で端から端まで動くため、同じ時間の幅のままだと、拍子が少ないほど弧の上で狭く見えます。
        ///         どの拍子でも弧の上で同じ広さになるよう、拍子が少ないほど時間の幅を広げます。
        ///     </para>
        /// </summary>
        /// <param name="beatCount"> 1小節に置く目印の数（拍子）です。 </param>
        /// <param name="startOffset"> 目印から成功範囲の始まりまでの差（小節単位）です。 </param>
        /// <param name="endOffset"> 目印から成功範囲の終わりまでの差（小節単位）です。 </param>
        /// <returns> 拍子の成功範囲がある場合はtrue。 </returns>
        public bool TryGetWindow(int beatCount, out float startOffset, out float endOffset)
        {
            startOffset = 0f;
            endOffset = 0f;
            if (beatCount <= 0)
            {
                return false;
            }

            if (!TryGetJustWidth(beatCount, out _)
                || !TryGetJustWidth((int)WINDOW_REFERENCE_BEAT, out float referenceWidth))
            {
                return false;
            }

            float halfWidth = referenceWidth * HALF * (int)WINDOW_REFERENCE_BEAT / beatCount;
            startOffset = -halfWidth;
            endOffset = halfWidth;
            return true;
        }

        /// <summary>
        ///     今の小節の中の位置が、拍子の目印の成功範囲に入っているか判定します。
        /// </summary>
        /// <param name="beatCount"> 1小節に置く目印の数（拍子）です。 </param>
        /// <returns> 成功範囲に入っている場合はtrue。 </returns>
        public bool IsOnMark(int beatCount)
        {
            return TryGetWindow(beatCount, out float startOffset, out float endOffset)
                && RhythmClockTiming.IsInMarkWindow(BarPhase, beatCount, startOffset, endOffset);
        }

        /// <summary>
        ///     今の小節の中の位置が、拍子の目印のジャスト範囲に入っているか判定します。
        ///     <para>
        ///         通常のリズムゲージのジャスト範囲と同じ時間の幅を、目印を中心に前後へ取ります。
        ///         この範囲はリズムUIには描きません。
        ///     </para>
        /// </summary>
        /// <param name="beatCount"> 1小節に置く目印の数（拍子）です。 </param>
        /// <returns> ジャスト範囲に入っている場合はtrue。 </returns>
        public bool IsJust(int beatCount)
        {
            if (beatCount <= 0 || !TryGetJustWidth(beatCount, out float width))
            {
                return false;
            }

            float halfWidth = width * HALF;
            return RhythmClockTiming.IsInMarkWindow(BarPhase, beatCount, -halfWidth, halfWidth);
        }

        private const float HALF = 0.5f;

        /// <summary> 成功範囲の広さの基準にする拍子です。時計型のUIで使う拍子のうち、間隔が一番短いものです。 </summary>
        private const BeatType WINDOW_REFERENCE_BEAT = BeatType.Eight;

        private readonly MusicSyncState _musicSyncState;
        private readonly RhythmJudgmentDefinition _judgmentDefinition;

        /// <summary>
        ///     間隔で判定するときの、拍子のジャスト範囲の幅を取得します。
        /// </summary>
        /// <param name="beatCount"> 拍子です。 </param>
        /// <param name="width"> ジャスト範囲の幅（小節単位）です。 </param>
        /// <returns> 拍子のジャスト範囲がある場合はtrue。 </returns>
        private bool TryGetJustWidth(int beatCount, out float width)
        {
            foreach (RhythmJudgmentRange range in _judgmentDefinition.JudgmentRanges)
            {
                if ((int)range.BeatType == beatCount)
                {
                    width = range.JustEndNormalized - range.JustStartNormalized;
                    return true;
                }
            }

            width = 0f;
            return false;
        }
    }
}
