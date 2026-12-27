using KillChord.Runtime.Adaptor.InGame.Skill.StatusVisual;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Skill.StatusVisual
{
    /// <summary>
    ///     スキルの効果が続いている間の表示を、毎フレーム更新するView。
    /// </summary>
    [AddComponentMenu("KillChord/View/Skill/StatusVisualLoopView")]
    public sealed class StatusVisualLoopView : MonoBehaviour
    {
        /// <summary>
        ///     更新するPresenterを受け取る。更新を止めるときはnullを渡す。
        /// </summary>
        /// <param name="presenter"> 状態を表示へ反映するPresenter。 </param>
        public void Initialize(StatusVisualPresenter presenter)
        {
            _presenter = presenter;
        }

        private StatusVisualPresenter _presenter;

        /// <summary>
        ///     キャラクターの移動が終わった後の位置へ表示を合わせる。
        /// </summary>
        private void LateUpdate()
        {
            _presenter?.Tick();
        }
    }
}
