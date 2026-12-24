using UnityEngine;

namespace KillChord.Runtime.Application.InGame.Enemy
{
    /// <summary>
    ///     敵から射線を通し、目標に直撃できるか判定する。
    /// </summary>
    public interface IEnemyRaycastDetectRepository
    {
        /// <summary> 射線が通っているか </summary>
        public bool IsTargetHitByRaycast { get; }

        /// <summary> 対象が攻撃範囲を出た時刻（秒）。予告の開始から一度も範囲に入っていなければnull。 </summary>
        public float? TargetExitTime { get; }
    }
}
