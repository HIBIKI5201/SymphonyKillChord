using UnityEngine;

namespace KillChord.Runtime.Application.InGame.Enemy
{
    /// <summary>
    ///     敵から射線を通し、目標に直撃できるか判定する。
    /// </summary>
    public class EnemyRaycastDetectService
    {

        /// <summary>
        ///     射線判定のリポジトリを指定して生成する。
        /// </summary>
        public EnemyRaycastDetectService(IEnemyRaycastDetectRepository raycastDetectRepo)
        {
            _raycastDetectRepo = raycastDetectRepo;
        }

        /// <summary> 射線が通っているか </summary>
        public bool IsTargetHitByRaycast => _raycastDetectRepo.IsTargetHitByRaycast;

        /// <summary> 対象が攻撃範囲を出た時刻（秒）。予告の開始から一度も範囲に入っていなければnull。 </summary>
        public float? TargetExitTime => _raycastDetectRepo.TargetExitTime;
       
        private IEnemyRaycastDetectRepository _raycastDetectRepo;
    }
}
