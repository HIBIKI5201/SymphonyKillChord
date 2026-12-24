using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     陣営の本拠地である城。体力が無くなった陣営の負けになる。
    /// </summary>
    public sealed class CastleEntity : IBattleTarget
    {
        /// <summary>
        ///     城を作成する。
        /// </summary>
        /// <param name="side"> 所属する陣営。 </param>
        /// <param name="center"> 中心の位置。 </param>
        /// <param name="size"> 1辺の長さ（メートル）。 </param>
        /// <param name="health"> 体力。 </param>
        /// <param name="defence"> 防御力。 </param>
        public CastleEntity(BattleSide side, PositionValue center, float size, HealthValue health, DefenceValue defence)
        {
            Side = side;
            Center = center;
            Defence = defence;
            _halfSize = MathF.Max(0f, size) / 2f;
            _health = health;
        }

        /// <inheritdoc />
        public BattleSide Side { get; }

        /// <summary> 中心の位置。 </summary>
        public PositionValue Center { get; }

        /// <inheritdoc />
        public DefenceValue Defence { get; }

        /// <summary> 現在の体力。 </summary>
        public HealthValue Health => _health;

        /// <inheritdoc />
        public bool IsDead => _health.IsEmpty;

        /// <inheritdoc />
        public PositionValue GetClosestPoint(PositionValue from)
        {
            // 四角い城の範囲に位置を収めると、最も近い表面の位置になる。
            float x = Math.Clamp(from.X, Center.X - _halfSize, Center.X + _halfSize);
            float z = Math.Clamp(from.Z, Center.Z - _halfSize, Center.Z + _halfSize);
            return new PositionValue(x, z);
        }

        /// <inheritdoc />
        public void TakeDamage(float damage)
        {
            _health = _health.Subtract(damage);
        }

        /// <summary>
        ///     体力を満タンに戻す。
        /// </summary>
        public void Restore()
        {
            _health = _health.Restore();
        }

        private readonly float _halfSize;
        private HealthValue _health;
    }
}
