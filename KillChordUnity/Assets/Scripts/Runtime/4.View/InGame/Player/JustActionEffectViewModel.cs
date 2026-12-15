using KillChord.Runtime.Adaptor.InGame.Player;
using System;

namespace KillChord.Runtime.View.InGame.Player
{
    /// <summary>
    ///     ジャスト攻撃・ジャスト回避の足元の演出をViewへ伝えるViewModel。
    /// </summary>
    public sealed class JustActionEffectViewModel : IJustActionEffectViewModel
    {
        /// <summary>
        ///     演出を再生するViewを受け取る。
        /// </summary>
        /// <param name="view"> 演出を再生するView。 </param>
        public JustActionEffectViewModel(JustActionEffectView view)
        {
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
        }

        /// <summary>
        ///     ジャスト攻撃の音波リングを出す。
        /// </summary>
        public void PlayJustAttack()
        {
            if (_view == null)
            {
                return;
            }

            _view.PlayJustAttack();
        }

        /// <summary>
        ///     ジャスト回避の音波リングと光の粒を出す。
        /// </summary>
        public void PlayJustDodge()
        {
            if (_view == null)
            {
                return;
            }

            _view.PlayJustDodge();
        }

        private readonly JustActionEffectView _view;
    }
}
