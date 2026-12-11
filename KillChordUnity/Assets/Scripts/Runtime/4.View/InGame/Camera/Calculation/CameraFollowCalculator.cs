using UnityEngine;

namespace KillChord.Runtime.View.InGame.Camera.Calculation
{
    /// <summary>
    ///     カメラの追従移動の制御を担当するクラス。
    /// </summary>
    public sealed class CameraFollowCalculator
    {
        /// <summary>
        ///     Camera View 用パラメータを受け取り、追従移動制御を初期化するコンストラクタ。
        /// </summary>
        /// <param name="parameter"> Camera View 用パラメータ。</param>
        public CameraFollowCalculator(CameraConfig parameter)
        {
            _parameter = parameter;
        }

        /// <summary>
        ///     追従対象の速度に基づいてカメラの中心オフセットを更新する。
        /// </summary>
        /// <param name="cameraCenterPosition"> カメラ中心のオフセット。参照渡しで更新される。</param>
        /// <param name="context"> 今フレームの更新コンテキスト。</param>
        public void Update(ref Vector3 cameraCenterPosition, in CameraUpdateContext context)
        {
            Vector3 targetFollowCenterOffset = -_followVelocity.UpdateFollowVelocity(context.FollowPosition, context.DeltaTime);
            targetFollowCenterOffset.y = 0;

            // オフセットの最大値を制限する
            if (targetFollowCenterOffset.sqrMagnitude >= _parameter.FollowOffsetPower * _parameter.FollowOffsetPower)
            {
                targetFollowCenterOffset.Normalize();
                targetFollowCenterOffset *= _parameter.FollowOffsetPower;
            }

            // 補間係数を指数減衰にし、フレームレートによらず同じ速さで収束させる（係数が 1 を超えないようにする）。
            float interpolationRatio = 1f - Mathf.Exp(-_parameter.FollowLerpSpeed * context.DeltaTime);
            cameraCenterPosition = Vector3.Lerp(cameraCenterPosition, targetFollowCenterOffset, interpolationRatio);
        }

        private readonly CameraConfig _parameter;
        private CameraFollowVelocityTracker _followVelocity;
    }
}
