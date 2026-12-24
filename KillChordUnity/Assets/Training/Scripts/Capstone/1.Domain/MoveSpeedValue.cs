using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     移動速度（メートル毎秒）を表す。1以上に保つ。
    /// </summary>
    public readonly struct MoveSpeedValue
    {
        /// <summary>
        ///     移動速度を作成する。
        /// </summary>
        /// <param name="value"> 移動速度。1未満は1として扱う。 </param>
        public MoveSpeedValue(float value)
        {
            _value = MathF.Max(MIN, value);
        }

        /// <summary> 移動速度。未初期化のまま使われても最低値を返す。 </summary>
        public float Value => MathF.Max(MIN, _value);

        private const float MIN = 1f;

        private readonly float _value;
    }
}
