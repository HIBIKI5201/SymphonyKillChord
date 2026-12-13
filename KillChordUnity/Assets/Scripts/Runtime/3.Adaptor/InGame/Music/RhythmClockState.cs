using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Utility.Constant;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Music
{
    /// <summary>
    ///     時計型のリズムUIを出しているかと、曲の小節に合わせた判定を持つStateです。
    ///     <para>
    ///         時計型のUIを出している間は、直前の入力からの間隔ではなく、
    ///         曲の小節の中の位置が目印のジャスト範囲に入っているかで攻撃の拍子を判定します。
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
        ///     拍子の目印から見たジャスト範囲を取得します。
        ///     <para>
        ///         間隔で判定するときのジャスト範囲と同じ幅を、目印を中心に前後へ取ります。
        ///         間隔の判定のジャスト範囲は直前の入力から数えるため後ろへ寄せてありますが、
        ///         時計型のUIは曲の小節そのものの位置で判定するため、目印の前後に均等に取ります。
        ///     </para>
        /// </summary>
        /// <param name="beatCount"> 1小節に置く目印の数（拍子）です。 </param>
        /// <param name="startOffset"> 目印からジャスト範囲の始まりまでの差（小節単位）です。 </param>
        /// <param name="endOffset"> 目印からジャスト範囲の終わりまでの差（小節単位）です。 </param>
        /// <returns> 拍子のジャスト範囲がある場合はtrue。 </returns>
        public bool TryGetWindow(int beatCount, out float startOffset, out float endOffset)
        {
            startOffset = 0f;
            endOffset = 0f;
            if (beatCount <= 0)
            {
                return false;
            }

            foreach (RhythmJudgmentRange range in _judgmentDefinition.JudgmentRanges)
            {
                if ((int)range.BeatType != beatCount)
                {
                    continue;
                }

                float halfWidth = (range.JustEndNormalized - range.JustStartNormalized) * HALF;
                startOffset = -halfWidth;
                endOffset = halfWidth;
                return true;
            }

            return false;
        }

        /// <summary>
        ///     今の小節の中の位置が、拍子の目印のジャスト範囲に入っているか判定します。
        /// </summary>
        /// <param name="beatCount"> 1小節に置く目印の数（拍子）です。 </param>
        /// <returns> ジャスト範囲に入っている場合はtrue。 </returns>
        public bool IsOnMark(int beatCount)
        {
            return TryGetWindow(beatCount, out float startOffset, out float endOffset)
                && RhythmClockTiming.IsInMarkWindow(BarPhase, beatCount, startOffset, endOffset);
        }

        private const float HALF = 0.5f;

        private readonly MusicSyncState _musicSyncState;
        private readonly RhythmJudgmentDefinition _judgmentDefinition;
    }
}
