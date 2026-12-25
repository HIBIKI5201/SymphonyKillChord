using UnityEngine;

namespace KillChord.Runtime.View.InGame.Camera.Calculation
{
    /// <summary>
    ///     カメラのロックオン時の回転制御を担当するクラス。
    /// </summary>
    public sealed class CameraLockOnRotationCalculator
    {
        /// <summary>
        ///     Camera View 用パラメータを受け取り、ロックオン回転制御を初期化するコンストラクタ。
        /// </summary>
        /// <param name="parameter"> Camera View 用パラメータ。</param>
        public CameraLockOnRotationCalculator(CameraConfig parameter)
        {
            _parameter = parameter;
        }

        /// <summary>
        ///     ロックオン対象方向へカメラボーンを滑らかに回転させる。
        ///     対象との角度がマージン内の場合はオフセットなし、マージン外の場合はマージンオフセットを適用し、プレイヤーモデルがフレーム内に収まるよう制御する。
        ///     上下は設定の見下ろし角を保ち、敵と地面の両方が見えるようにする。
        ///     プレイヤーと対象が同一 XZ 座標の場合、またはカメラの前方向の XZ 成分がゼロの場合は更新をスキップする。
        /// </summary>
        /// <param name="cameraBoneRotation"> 更新対象のカメラボーン回転。参照渡しで更新される。</param>
        /// <param name="context"> 今フレームの更新コンテキスト。</param>
        /// <param name="targetPosition"> ロックオン対象のワールド座標。</param>
        /// <param name="settingSpeedScale"> 設定画面の追従速度による回転の倍率。</param>
        public void Update(
            ref Quaternion cameraBoneRotation,
            in CameraUpdateContext context,
            in Vector3 targetPosition,
            float settingSpeedScale)
        {
            if (!TryCalcTargetRotation(context.FollowPosition, targetPosition, cameraBoneRotation, out Quaternion target, out float angle))
            {
                return;
            }

            // 左右の差だけで速さを決めると、正面の敵を捉えたときに見下ろし角へ戻るのが遅れるため、上下の差も見る。
            float rotationGap = Mathf.Max(angle, Quaternion.Angle(cameraBoneRotation, target));
            float speedRatio = Mathf.Clamp01(rotationGap / _parameter.LockOnRotationSpeedAngleRange);
            float effectiveSpeed = Mathf.Lerp(_parameter.LockOnRotationMinSpeed, _parameter.BoneRotateSpeed, speedRatio)
                * Mathf.Max(0f, _parameter.LockOnRotationSpeedScale)
                * Mathf.Max(0f, settingSpeedScale);
            cameraBoneRotation = Quaternion.Slerp(cameraBoneRotation, target, 1f - Mathf.Exp(-effectiveSpeed * context.DeltaTime));
        }

        /// <summary>
        ///     ロックオン時のボーンの目標回転を取得する。
        ///     対象との角度がマージン内の場合はオフセットなし、マージン外の場合はマージンオフセットを適用した回転を返すことで、プレイヤーモデルが常にフレーム内に収まることを保証する。
        ///     プレイヤーと対象が同一 XZ 座標の場合、またはカメラの前方向の XZ 成分がゼロの場合は false を返し、<paramref name="targetRotation"/> は現在の回転をそのまま返す。
        /// </summary>
        /// <param name="followPosition"> 追従対象のワールド座標。</param>
        /// <param name="targetPosition"> ロックオン対象のワールド座標。</param>
        /// <param name="currentBoneRotation"> 現在のカメラボーン回転。</param>
        /// <param name="targetRotation"> 計算した目標回転。計算不能な場合は <paramref name="currentBoneRotation"/> をそのまま返す。</param>
        /// <returns> 目標回転を計算できた場合は true、計算不能な場合は false。</returns>
        public bool TryGetTargetRotation(
            in Vector3 followPosition,
            in Vector3 targetPosition,
            in Quaternion currentBoneRotation,
            out Quaternion targetRotation)
        {
            return TryCalcTargetRotation(followPosition, targetPosition, currentBoneRotation, out targetRotation, out _);
        }

        private readonly CameraConfig _parameter;

        /// <summary>
        ///     対象方向へのボーン目標回転を計算する共通ロジック。
        ///     対象との角度がマージン内の場合はオフセットなし、マージン外の場合は外積の Y 成分でカメラが対象の左右どちらにいるかを判定し、マージンオフセットを適用した目標回転を返す。
        ///     プレイヤーと対象が同一 XZ 座標の場合、またはカメラの前方向の XZ 成分がゼロの場合は false を返す。
        /// </summary>
        /// <param name="followPosition"> 追従対象のワールド座標。</param>
        /// <param name="targetPosition"> ロックオン対象のワールド座標。</param>
        /// <param name="currentBoneRotation"> 現在のカメラボーン回転。</param>
        /// <param name="targetRotation"> 計算した目標回転。計算不能な場合は <paramref name="currentBoneRotation"/> をそのまま返す。</param>
        /// <param name="angle"> 対象方向と現在のカメラ前方との角度差。</param>
        /// <returns> 目標回転を計算できた場合は true、計算不能な場合は false。</returns>
        private bool TryCalcTargetRotation(
            in Vector3 followPosition,
            in Vector3 targetPosition,
            in Quaternion currentBoneRotation,
            out Quaternion targetRotation,
            out float angle)
        {
            targetRotation = currentBoneRotation;
            angle = 0f;

            Vector3 followDir = targetPosition - followPosition;
            followDir.y = 0;
            if (followDir.sqrMagnitude <= float.Epsilon)
            {
                return false;
            }

            Vector3 cameraDir = currentBoneRotation * Vector3.forward;
            cameraDir.y = 0;
            if (cameraDir.sqrMagnitude <= float.Epsilon)
            {
                return false;
            }

            angle = Vector3.Angle(followDir, cameraDir);
            float lockOnAngleMargin = _parameter.LockOnAngleMargin;
            if (angle <= lockOnAngleMargin)
            {
                // すでにマージン内にいる場合は、マージンオフセットなしの回転を返す
                targetRotation = Quaternion.LookRotation(followDir, Vector3.up)
                    * Quaternion.Euler(_parameter.LookDownAngle, 0f, 0f);
                return true;
            }

            float crossY = Vector3.Cross(followDir, cameraDir).y;

            // 外積の Y 成分でカメラが対象の左右どちらにいるかを判定し、マージンオフセットの方向を決定する。
            targetRotation = Quaternion.LookRotation(followDir, Vector3.up)
                * Quaternion.Euler(_parameter.LookDownAngle, crossY <= 0 ? -lockOnAngleMargin : lockOnAngleMargin, 0f);

            return true;
        }
    }
}
