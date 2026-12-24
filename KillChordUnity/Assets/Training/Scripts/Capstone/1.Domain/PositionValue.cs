using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     平坦な戦場での位置（メートル）を表す。
    ///     <para> Domain 層は UnityEngine に依存しないため、Vector3 の代わりに使う。 </para>
    /// </summary>
    public readonly struct PositionValue
    {
        /// <summary>
        ///     位置を作成する。
        /// </summary>
        /// <param name="x"> 横方向の位置。 </param>
        /// <param name="z"> 縦方向の位置。 </param>
        public PositionValue(float x, float z)
        {
            X = x;
            Z = z;
        }

        /// <summary> 横方向の位置。 </summary>
        public float X { get; }

        /// <summary> 縦方向の位置。プレイヤー陣地がマイナス、敵陣地がプラス。 </summary>
        public float Z { get; }

        /// <summary>
        ///     2点の距離を返す。
        /// </summary>
        /// <param name="other"> もう一方の位置。 </param>
        /// <returns> 距離（メートル）。 </returns>
        public float GetDistanceTo(PositionValue other)
        {
            float x = X - other.X;
            float z = Z - other.Z;
            return MathF.Sqrt(x * x + z * z);
        }
    }
}
