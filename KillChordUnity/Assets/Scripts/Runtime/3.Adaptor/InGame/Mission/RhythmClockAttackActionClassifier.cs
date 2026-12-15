using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     時計型のリズムUIを出している間は、曲の小節の目印で攻撃の拍子を決めるクラスです。
    ///     <para>
    ///         針が目印のジャスト範囲にある拍子（1・2・4・8拍子）の攻撃を行動にし、
    ///         どれかの目印のジャスト範囲に入っていれば、Just攻撃も数えます。
    ///         時計型のUIを出していない間は、通常の判定に任せます。
    ///     </para>
    /// </summary>
    public sealed class RhythmClockAttackActionClassifier : IAttackActionClassifier
    {
        /// <summary>
        ///     時計型のUIの状態と、時計を出していない間の判定を指定して生成します。
        /// </summary>
        /// <param name="clockState"> 時計型のリズムUIの状態です。 </param>
        /// <param name="fallback"> 時計を出していない間に使う判定です。 </param>
        public RhythmClockAttackActionClassifier(RhythmClockState clockState, IAttackActionClassifier fallback)
        {
            _clockState = clockState ?? throw new ArgumentNullException(nameof(clockState));
            _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
        }

        /// <inheritdoc />
        public void Classify(BeatType beatType, bool isJustHit, List<MissionActionKind> actions)
        {
            if (!_clockState.IsClockMode)
            {
                _fallback.Classify(beatType, isJustHit, actions);
                return;
            }

            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            bool isOnAnyMark = false;
            for (int i = 0; i < CLOCK_MARK_BEATS.Length; i++)
            {
                if (_clockState.IsOnMark((int)CLOCK_MARK_BEATS[i]))
                {
                    actions.Add(MissionAttackActionKinds.FromBeatType(CLOCK_MARK_BEATS[i]));
                    isOnAnyMark = true;
                }
            }

            // 目印のジャスト範囲はゲージのジャストと同じ幅なので、範囲に入った攻撃はJust攻撃として数える。
            if (isOnAnyMark)
            {
                actions.Add(MissionActionKind.JustAttack);
            }
        }

        /// <summary> 時計型のUIで目印を出す拍子です。3拍子と6拍子は使いません。 </summary>
        private static readonly BeatType[] CLOCK_MARK_BEATS =
        {
            BeatType.One, BeatType.Two, BeatType.Four, BeatType.Eight,
        };

        private readonly RhythmClockState _clockState;
        private readonly IAttackActionClassifier _fallback;
    }
}
