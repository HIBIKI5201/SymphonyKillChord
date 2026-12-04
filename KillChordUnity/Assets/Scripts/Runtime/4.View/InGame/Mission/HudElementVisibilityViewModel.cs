using KillChord.Runtime.Adaptor.InGame.Mission;
using System;

namespace KillChord.Runtime.View.InGame.Mission
{
    /// <summary>
    ///     目標ステップで隠したUIの状態を、1つのUIのViewへ反映するViewModelです。
    /// </summary>
    public sealed class HudElementVisibilityViewModel : IDisposable
    {
        /// <summary>
        ///     Viewと対象のUIの出し入れを指定して生成し、今の状態を反映して変化を購読します。
        /// </summary>
        /// <param name="view"> 出し入れするUIのViewです。 </param>
        /// <param name="visibility"> 対象のUIを出しているかを伝えるクラスです。 </param>
        public HudElementVisibilityViewModel(HudElementVisibilityView view, MissionHudElementVisibility visibility)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _visibility = visibility ?? throw new ArgumentNullException(nameof(visibility));
            _visibility.OnVisibilityChanged += Apply;
            Apply();
        }

        /// <summary>
        ///     状態の変化の購読を解除します。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _visibility.OnVisibilityChanged -= Apply;
        }

        private readonly HudElementVisibilityView _view;
        private readonly MissionHudElementVisibility _visibility;
        private bool _isDisposed;

        /// <summary> 今の状態をViewへ反映します。 </summary>
        private void Apply()
        {
            if (_view == null)
            {
                return;
            }

            _view.SetVisible(_visibility.IsVisible);
        }
    }
}
