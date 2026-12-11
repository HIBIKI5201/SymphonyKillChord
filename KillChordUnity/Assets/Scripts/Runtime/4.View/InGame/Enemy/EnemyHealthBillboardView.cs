using UnityEngine;

namespace KillChord.Runtime.View.InGame.Enemy
{
    /// <summary>
    ///     敵のHP表示を常にカメラの方に向けるためのViewクラス。
    /// </summary>
    [AddComponentMenu("KillChord/View/Enemy/EnemyHealthBillboardView")]
    public class EnemyHealthBillboardView : MonoBehaviour
    {
        /// <summary>
        ///     HP表示を向けるカメラを設定する。
        /// </summary>
        /// <param name="targetCamera"> 向けるカメラ。nullの場合は今のカメラを保つ。 </param>
        public void SetTargetCamera(UnityEngine.Camera targetCamera)
        {
            // Inspectorで設定したカメラは、渡されたカメラが無いときに残す。
            if (targetCamera != null)
            {
                _targetCamera = targetCamera;
            }
        }

        [SerializeField, Tooltip("ターゲットとなるカメラ。未設定の場合は初期化で渡されたカメラを使う。")]
        private UnityEngine.Camera _targetCamera;

        /// <summary>
        ///     HP 表示を常にカメラの方へ向ける。
        /// </summary>
        private void LateUpdate()
        {
            if (_targetCamera == null)
            {
                return;
            }

            transform.forward = _targetCamera.transform.forward;
        }
    }
}
