using UnityEngine;

namespace KillChord.Runtime.View.InGame.Mission
{
    /// <summary>
    ///     目標ステップで個別に出し入れするUIの根元に付け、CanvasGroupで出す・隠すを切り替えるViewです。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class HudElementVisibilityView : MonoBehaviour
    {
        /// <summary>
        ///     UIを出すか隠すかを切り替えます。隠している間は入力も受け付けません。
        /// </summary>
        /// <param name="isVisible"> 出す場合はtrue、隠す場合はfalse。 </param>
        public void SetVisible(bool isVisible)
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null)
                {
                    _canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }

            _canvasGroup.alpha = isVisible ? VISIBLE_ALPHA : HIDDEN_ALPHA;
            _canvasGroup.blocksRaycasts = isVisible;
        }

        private const float VISIBLE_ALPHA = 1f;
        private const float HIDDEN_ALPHA = 0f;

        /// <summary> 出し入れに使うCanvasGroup。 </summary>
        private CanvasGroup _canvasGroup;
    }
}
