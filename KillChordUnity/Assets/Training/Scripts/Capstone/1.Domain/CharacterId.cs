using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     戦場にいるミニオン1体を識別する値。
    /// </summary>
    public readonly struct CharacterId : IEquatable<CharacterId>
    {
        /// <summary>
        ///     識別番号を指定して作成する。
        /// </summary>
        /// <param name="value"> 識別番号。 </param>
        public CharacterId(int value)
        {
            Value = value;
        }

        /// <summary> 識別番号。 </summary>
        public int Value { get; }

        /// <summary>
        ///     同じミニオンを指しているかを返す。
        /// </summary>
        /// <param name="other"> 比較する相手。 </param>
        /// <returns> 同じならtrue。 </returns>
        public bool Equals(CharacterId other)
        {
            return Value == other.Value;
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return obj is CharacterId other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return Value;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return $"Character#{Value}";
        }
    }
}
