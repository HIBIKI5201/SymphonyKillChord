using KillChord.Runtime.Application.InGame.Enemy;
using UnityEngine;

namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     敵から射線を通し、目標に直撃できるか判定する。
    /// </summary>
    public class EnemyRaycastDetectController : IEnemyRaycastDetectRepository
    {
        /// <summary>
        ///     射線判定の ViewModel を指定して生成する。
        /// </summary>
        public EnemyRaycastDetectController(IEnemyRaycastDetectViewModel model)
        {
            _model = model;
        }
        /// <summary> 射線が通っているか </summary>
        public bool IsTargetHitByRaycast => _model.IsTargetHitByRaycast;

        /// <summary> 対象が攻撃範囲を出た時刻（秒）。予告の開始から一度も範囲に入っていなければnull。 </summary>
        public float? TargetExitTime => _model.TargetExitTime;

        private IEnemyRaycastDetectViewModel _model;
    }
}
