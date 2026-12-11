using KillChord.Runtime.Adaptor.InGame.UI;
using R3;
using System;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.UI
{
    using Camera = UnityEngine.Camera;

    /// <summary>
    ///     ロックオンHUDの表示値を保持し、Viewへ公開する。
    /// </summary>
    public sealed class HUDEnemyHealthViewModel : IHUDEnemyHealthViewModel, IDisposable
    {
        /// <summary>
        ///     HUDの位置計算に使うカメラを受け取って生成する。
        /// </summary>
        /// <param name="camera"> 敵の位置をスクリーン座標へ変換するカメラ。 </param>
        public HUDEnemyHealthViewModel(Camera camera)
        {
            _camera = camera;
            if (_camera == null)
            {
                Debug.LogError($"[{nameof(HUDEnemyHealthViewModel)}] カメラが渡されていないため、HUDを表示しません。");
            }
        }

        /// <summary> 最大体力に対する現在体力の比率。最大体力が0以下のときは0。 </summary>
        public ReadOnlyReactiveProperty<float> HealthRatio => _healthRatio;

        /// <summary> HUDの表示状態。 </summary>
        public ReadOnlyReactiveProperty<LockOnDisplayState> DisplayState => _displayState;

        /// <summary> HUDを表示するスクリーン座標。 </summary>
        public ReadOnlyReactiveProperty<Vector2> UiPosition => _uiPosition;

        /// <summary>
        ///     保持しているReactivePropertyを破棄する。
        /// </summary>
        public void Dispose()
        {
            _healthRatio.Dispose();
            _displayState.Dispose();
            _uiPosition.Dispose();
        }

        /// <summary>
        ///     DTOの値をロックオンHUDの表示値へ反映する。
        /// </summary>
        /// <param name="dto"> 反映する表示情報。 </param>
        public void Update(in HUDEnemyHealthDTO dto)
        {
            // カメラが無い、または破棄された場合は、位置を求められないため隠す。
            if (_camera == null)
            {
                _displayState.Value = LockOnDisplayState.Hidden;
                return;
            }

            Transform cameraTransform = _camera.transform;
            bool isBehindCamera = Vector3.Dot(cameraTransform.forward, dto.TargetPosition - cameraTransform.position) < 0f;

            _healthRatio.Value = dto.MaxHealth > 0f ? dto.CurrentHealth / dto.MaxHealth : 0f;
            _displayState.Value = isBehindCamera ? LockOnDisplayState.Hidden : dto.DisplayState;

            if (dto.DisplayState != LockOnDisplayState.Hidden && !isBehindCamera)
            {
                _uiPosition.Value = _camera.WorldToScreenPoint(dto.TargetPosition);
            }
        }

        private readonly Camera _camera;
        private readonly ReactiveProperty<float> _healthRatio = new();
        private readonly ReactiveProperty<LockOnDisplayState> _displayState = new();
        private readonly ReactiveProperty<Vector2> _uiPosition = new();
    }
}
