using UnityEngine;

namespace KillChord.Runtime.View.InGame.UI
{
    /// <summary>
    ///     プラットフォームによってUIの表示/非表示を切り替えるクラス。
    /// </summary>
    [AddComponentMenu("KillChord/View/UI/PlatformSpecificUI")]
    public class PlatformSpecificUI : MonoBehaviour
    {
        [Header("スマホ用のUIをEditorで表示するか")]
        [SerializeField, Tooltip("エディタ上でスマホ用の UI を表示するか。")]
        private bool _showInEditor = false;

        /// <summary>
        ///     実行中のプラットフォームに応じて UI の表示を切り替える。
        ///     エディタでは、ビルド対象がスマホのときだけ設定に従って表示する。
        /// </summary>
        private void Awake()
        {
            // UNITY_ANDROID / UNITY_IOS はエディタでもビルド対象に合わせて定義されるため、UnityEditor を参照しなくてよい。
#if UNITY_ANDROID || UNITY_IOS
            bool isMobileTarget = true;
#else
            bool isMobileTarget = false;
#endif
            bool isVisible = isMobileTarget && (!UnityEngine.Application.isEditor || _showInEditor);
            gameObject.SetActive(isVisible);
        }
    }
}
