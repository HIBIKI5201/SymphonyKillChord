using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     ユニットを出すときに使う兵力を表す。0以上に保つ。
    /// </summary>
    public readonly struct UnitCostValue
    {
        /// <summary>
        ///     コストを作成する。
        /// </summary>
        /// <param name="value"> コスト。マイナスは0として扱う。 </param>
        public UnitCostValue(int value)
        {
            Value = Math.Max(0, value);
        }

        /// <summary> コスト。 </summary>
        public int Value { get; }
    }
}
