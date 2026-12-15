using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Music
{
    /// <summary>
    ///     時計型のリズムUIを出している間だけ、攻撃のジャスト成否を時計の目印で決め直して通知するSignalです。
    ///     <para>
    ///         時計を出している間は、針がどれかの目印のジャスト範囲にあるときだけジャストとします。
    ///         ジャストの音・演出・振動が、時計の表示と同じ判定で出るようにするためです。
    ///         時計を出していない間は、元のSignalの判定をそのまま通知します。
    ///     </para>
    /// </summary>
    public sealed class RhythmClockAttackSignal : IPlayerAttackSignal, IDisposable
    {
        /// <summary>
        ///     元のSignalと時計型のUIの状態を指定して生成します。
        /// </summary>
        /// <param name="inner"> 攻撃成立を通知する元のSignalです。 </param>
        /// <param name="clockState"> 時計型のリズムUIの状態です。 </param>
        public RhythmClockAttackSignal(IPlayerAttackSignal inner, RhythmClockState clockState)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _clockState = clockState ?? throw new ArgumentNullException(nameof(clockState));
            _inner.OnAttackExecuted += HandleAttackExecuted;
        }

        /// <inheritdoc />
        public event Action<int, bool> OnAttackExecuted;

        /// <inheritdoc />
        public void Push(in PlayerAttackDto dto)
        {
            _inner.Push(dto);
        }

        /// <summary>
        ///     元のSignalの購読を解除します。
        /// </summary>
        public void Dispose()
        {
            if (_inner == null)
            {
                return;
            }

            _inner.OnAttackExecuted -= HandleAttackExecuted;
            _inner = null;
            OnAttackExecuted = null;
        }

        /// <summary> 時計型のUIで目印を出す拍子です。判定の定義に無い拍子は、目印に数えません。 </summary>
        private static readonly BeatType[] CLOCK_MARK_BEATS =
        {
            BeatType.One, BeatType.Two, BeatType.Four, BeatType.Eight,
        };

        private readonly RhythmClockState _clockState;
        private IPlayerAttackSignal _inner;

        /// <summary>
        ///     元のSignalの攻撃成立を受け取り、時計を出している間はジャスト成否を時計の目印で決め直して通知します。
        /// </summary>
        /// <param name="beatCount"> 攻撃の拍種です。 </param>
        /// <param name="isJustHit"> 元のSignalのジャスト成否です。 </param>
        private void HandleAttackExecuted(int beatCount, bool isJustHit)
        {
            bool isJust = _clockState.IsClockMode
                ? IsOnAnyMark()
                : isJustHit;
            OnAttackExecuted?.Invoke(beatCount, isJust);
        }

        /// <summary>
        ///     針がどれかの目印のジャスト範囲にあるか判定します。
        /// </summary>
        /// <returns> どれかの目印のジャスト範囲にある場合はtrue。 </returns>
        private bool IsOnAnyMark()
        {
            for (int i = 0; i < CLOCK_MARK_BEATS.Length; i++)
            {
                if (_clockState.IsOnMark((int)CLOCK_MARK_BEATS[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
