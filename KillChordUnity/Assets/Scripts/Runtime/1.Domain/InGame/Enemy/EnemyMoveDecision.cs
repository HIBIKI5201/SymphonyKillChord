using UnityEngine;

namespace KillChord.Runtime.Domain.InGame.Enemy
{
    /// <summary>
    ///     敵移動の結果を表す構造体。
    ///     敵が移動すべきか、移動先の座標、移動速度を含む。
    /// </summary>
    public readonly struct EnemyMoveDecision
    {
        /// <summary>
        ///     移動するか、移動先、移動速度を指定して生成する。
        /// </summary>
        public EnemyMoveDecision(bool shouldMove, Vector3 destination, float speed)
        {
            IsMoveRequired = shouldMove;
            Destination = destination;
            Speed = speed;
        }

        /// <summary> 移動すべきか </summary>
        public bool IsMoveRequired { get; }
        /// <summary> 目的位置 </summary>
        public Vector3 Destination { get; }
        /// <summary> 移動速度 </summary>
        public float Speed { get; }
    }
}
