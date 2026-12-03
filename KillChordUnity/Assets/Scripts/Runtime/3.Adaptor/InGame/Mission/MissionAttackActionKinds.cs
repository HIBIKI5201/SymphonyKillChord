using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     拍子と、その拍子の攻撃の行動を対応させます。
    /// </summary>
    public static class MissionAttackActionKinds
    {
        /// <summary>
        ///     拍子を、その拍子の攻撃の行動に変換します。
        /// </summary>
        /// <param name="beatType"> 攻撃の拍子です。 </param>
        /// <returns> 拍子の攻撃の行動です。対応がない場合は<see cref="MissionActionKind.Attack"/>です。 </returns>
        public static MissionActionKind FromBeatType(BeatType beatType)
        {
            return beatType switch
            {
                BeatType.One => MissionActionKind.AttackOneBeat,
                BeatType.Two => MissionActionKind.AttackTwoBeat,
                BeatType.Three => MissionActionKind.AttackThreeBeat,
                BeatType.Four => MissionActionKind.AttackFourBeat,
                BeatType.Six => MissionActionKind.AttackSixBeat,
                BeatType.Eight => MissionActionKind.AttackEightBeat,
                _ => MissionActionKind.Attack,
            };
        }
    }
}
