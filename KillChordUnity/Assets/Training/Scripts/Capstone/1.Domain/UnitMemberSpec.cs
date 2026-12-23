using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     ユニットに含まれるミニオンの種類と人数。
    /// </summary>
    public readonly struct UnitMemberSpec
    {
        /// <summary>
        ///     種類と人数を指定して作成する。
        /// </summary>
        /// <param name="kind"> ミニオンの種類。 </param>
        /// <param name="count"> 人数。マイナスは0として扱う。 </param>
        public UnitMemberSpec(CharacterKind kind, int count)
        {
            Kind = kind;
            Count = Math.Max(0, count);
        }

        /// <summary> ミニオンの種類。 </summary>
        public CharacterKind Kind { get; }

        /// <summary> 人数。 </summary>
        public int Count { get; }
    }
}
