using UnityEngine;

namespace KillChord.Runtime.View.InGame.Camera.Calculation
{
    /// <summary>
    ///     カメラのフリー視点での回転制御を担当するクラス。
    /// </summary>
    public sealed class CameraFreeLookRotationCalculator
    {
        /// <summary>
        ///     Camera View 用パラメータを受け取り、フリー視点回転制御を初期化するコンストラクタ。
        /// </summary>
        /// <param name="parameter"> Camera View 用パラメータ。</param>
        public CameraFreeLookRotationCalculator(CameraConfig parameter)
        {
            _parameter = parameter;
        }

        /// <summary>
        ///     入力値をもとにカメラボーンのヨー・ピッチ回転を更新する。
        /// </summary>
        /// <param name="cameraBoneRotation"> 更新対象のカメラボーン回転。参照渡しで更新される。</param>
        /// <param name="context"> 今フレームの更新コンテキスト。</param>
        public void Update(ref Quaternion cameraBoneRotation, in CameraUpdateContext context)
        {
            Vector3 euler = cameraBoneRotation.eulerAngles;

            // Unity のオイラー X 軸は0〜360で返るため、負方向（仰角）を正規化する
            if (euler.x > EULER_ANGLE_HALF)
            {
                euler.x -= EULER_ANGLE_FULL;
            }
            float yaw = euler.y;
            float pitch = euler.x - context.Input.y * _parameter.FollowRotationSpeed * context.DeltaTime;

            if (context.Input.sqrMagnitude >= _parameter.MoveFollowIdleLookThreshold * _parameter.MoveFollowIdleLookThreshold)
            {
                yaw += context.Input.x * _parameter.FollowRotationSpeed * context.DeltaTime;
            }
            else
            {
                float turnInput = Mathf.Clamp(context.MoveInput.x, -1f, 1f);
                yaw += turnInput * _parameter.MoveFollowRotationSpeed * context.DeltaTime;
            }

            // ピッチ角の制限
            pitch = Mathf.Clamp(pitch, _parameter.PitchRange.x, _parameter.PitchRange.y);

            cameraBoneRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        /// <summary> オイラー角の半周（負方向ピッチの正規化に使用する閾値）。 </summary>
        private const float EULER_ANGLE_HALF = 180f;

        /// <summary> オイラー角の全周（負方向ピッチの正規化に使用するオフセット）。 </summary>
        private const float EULER_ANGLE_FULL = 360f;

        private readonly CameraConfig _parameter;
    }
}
