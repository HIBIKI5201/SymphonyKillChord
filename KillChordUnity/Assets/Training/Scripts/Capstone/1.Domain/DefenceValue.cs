using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     防御力を表す。ダメージを割る値なので1以上に保つ。
    /// </summary>
    public readonly struct DefenceValue
    {
        /// <summary>
        ///     防御力を作成する。
        /// </summary>
        /// <param name="value"> 防御力。1未満は1として扱う。 </param>
        public DefenceValue(float value)
        {
            _value = MathF.Max(MIN, value);
        }

        /// <summary> 防御力。未初期化のまま使われても最低値を返す。 </summary>
        public float Value => MathF.Max(MIN, _value);

        private const float MIN = 1f;

        private readonly float _value;
    }
}
