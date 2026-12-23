using UnityEngine;

namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     敵の射線判定ViewModel。
    /// </summary>
    public interface IEnemyRaycastDetectViewModel
    {
        /// <summary>
        ///     敵から対象への射線が直撃できるか判定する。
        /// </summary>
        /// <returns></returns>
        public bool IsTargetHitByRaycast { get; }

        /// <summary> 対象が攻撃範囲を出た時刻（秒）。予告の開始から一度も範囲に入っていなければnull。 </summary>
        public float? TargetExitTime { get; }
    }
}
