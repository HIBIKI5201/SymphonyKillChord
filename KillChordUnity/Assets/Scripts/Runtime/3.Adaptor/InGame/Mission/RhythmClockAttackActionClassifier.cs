using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     時計型のリズムUIを出している間は、振り子が成功範囲にある攻撃だけを拍子の行動にするクラスです。
    ///     <para>
    ///         拍子とジャスト成否は、攻撃の時点で<see cref="RhythmClockAttackJudge"/>が振り子の位置から決めています。
    ///         範囲を外した攻撃は、間隔の拍子が課題と同じでも数えません。
    ///         時計型のUIを出していない間は、通常の判定に任せます。
    ///     </para>
    /// </summary>
    public sealed class RhythmClockAttackActionClassifier : IAttackActionClassifier
    {
        /// <summary>
        ///     時計型のUIの状態と、通常の判定を指定して生成します。
        /// </summary>
        /// <param name="clockState"> 時計型のリズムUIの状態です。 </param>
        /// <param name="fallback"> 行動に分ける通常の判定です。 </param>
        public RhythmClockAttackActionClassifier(RhythmClockState clockState, IAttackActionClassifier fallback)
        {
            _clockState = clockState ?? throw new ArgumentNullException(nameof(clockState));
            _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
        }

        /// <inheritdoc />
        public void Classify(BeatType beatType, bool isJustHit, List<MissionActionKind> actions)
        {
            if (_clockState.IsClockMode && !_clockState.IsOnMark((int)beatType))
            {
                return;
            }

            _fallback.Classify(beatType, isJustHit, actions);
        }

        private readonly RhythmClockState _clockState;
        private readonly IAttackActionClassifier _fallback;
    }
}
