using UnityEngine;

namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     敵の移動指示に関するデータを保持する構造体。
    /// </summary>
    public readonly struct EnemyMoveInstruction
    {
        /// <summary>
        ///     移動するか、移動先、移動速度を指定して生成する。
        /// </summary>
        public EnemyMoveInstruction(bool shouldMove, Vector3 destination, float moveSpeed)
        {
            IsMoveRequired = shouldMove;
            Destination = destination;
            MoveSpeed = moveSpeed;
        }

        /// <summary> 移動すべきか </summary>
        public bool IsMoveRequired { get; }
        /// <summary> 目的位置 </summary>
        public Vector3 Destination { get; }
        /// <summary> 移動速度 </summary>
        public float MoveSpeed { get; }
    }
}
