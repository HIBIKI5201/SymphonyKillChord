using System;

namespace KillChord.Runtime.Domain.InGame.Mission
{
    /// <summary>
    ///     ミッション中にプレイヤーが移動した距離の合計を表す値オブジェクト。
    /// </summary>
    public readonly struct MissionMovedDistance : IEquatable<MissionMovedDistance>
    {
        /// <summary>
        ///     移動した距離を指定して生成します。
        /// </summary>
        /// <param name="value"> 移動した距離（m）です。0以上の有限の値です。 </param>
        public MissionMovedDistance(float value)
        {
            if (value < 0f || float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            Value = value;
        }

        /// <summary> 移動した距離（m）です。 </summary>
        public float Value { get; }

        /// <summary>
        ///     移動した距離を足した値を返します。
        /// </summary>
        /// <param name="distance"> 足す距離（m）です。0以上の有限の値です。 </param>
        /// <returns> 足した後の値です。 </returns>
        public MissionMovedDistance Add(float distance)
        {
            if (distance < 0f || float.IsNaN(distance) || float.IsInfinity(distance))
            {
                throw new ArgumentOutOfRangeException(nameof(distance));
            }

            return new MissionMovedDistance(Value + distance);
        }

        /// <inheritdoc />
        public bool Equals(MissionMovedDistance other)
        {
            return Value.Equals(other.Value);
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return obj is MissionMovedDistance other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }
    }
}
