using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     直前の入力からの間隔で決まった攻撃の判定を、そのまま行動にするクラスです。通常の判定です。
    /// </summary>
    public sealed class IntervalAttackActionClassifier : IAttackActionClassifier
    {
        /// <inheritdoc />
        public void Classify(BeatType beatType, bool isJustHit, List<MissionActionKind> actions)
        {
            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            MissionActionKind beatKind = MissionAttackActionKinds.FromBeatType(beatType);
            if (beatKind != MissionActionKind.Attack)
            {
                actions.Add(beatKind);
            }

            // Just攻撃は拍子の色を問わずに数える。
            if (isJustHit)
            {
                actions.Add(MissionActionKind.JustAttack);
            }
        }
    }
}
