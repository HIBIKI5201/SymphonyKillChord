using LitMotion;

namespace KillChord.Runtime.View.InGame.Camera.Calculation
{
    /// <summary>
    ///     ジャスト回避の瞬間に画角を広げ、短い時間で元へ戻す量を計算するクラス。
    /// </summary>
    public sealed class CameraFovPunchCalculator
    {
        /// <summary> 現在の画角に足す角度（度）。 </summary>
        public float FovOffset => _fovOffset;

        /// <summary>
        ///     画角の演出を要求する。発生中のシェイクのほうが優先度が高いときは無視する。
        ///     再生中に要求した場合は、重ねずに最初からやり直す。
        /// </summary>
        /// <param name="angle"> 広げる角度（度）。 </param>
        /// <param name="duration"> 元へ戻すまでの秒数。 </param>
        /// <param name="priority"> この演出の優先度。 </param>
        /// <param name="activeShakePriority"> 発生中のシェイクの優先度。 </param>
        /// <returns> 演出を始めた場合はtrue。 </returns>
        public bool TryPlay(float angle, float duration, int priority, int activeShakePriority)
        {
            if (angle <= 0f || duration <= 0f || activeShakePriority > priority)
            {
                return false;
            }

            Cancel();
            _fovOffset = angle;
            _handle = LMotion.Create(angle, 0f, duration)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(this, static (value, state) => state._fovOffset = value);
            return true;
        }

        /// <summary>
        ///     演出を打ち切り、画角を元へ戻す。
        /// </summary>
        public void Cancel()
        {
            _handle.TryCancel();
            _fovOffset = 0f;
        }

        private MotionHandle _handle;
        private float _fovOffset;
    }
}
