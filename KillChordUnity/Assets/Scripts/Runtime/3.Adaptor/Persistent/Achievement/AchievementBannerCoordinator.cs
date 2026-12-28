using KillChord.Runtime.Domain.Persistent.Achievement;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     解除バナーを出してよい間だけ、積まれた順に1件ずつ表示する。
    ///     <para> 戦闘中は積むだけにして、リザルトやホームに移ってから表示する。 </para>
    /// </summary>
    public sealed class AchievementBannerCoordinator
    {
        /// <summary>
        ///     表示先を受け取って初期化する。最初は表示を止めた状態にする。
        /// </summary>
        /// <param name="presenter"> 表示内容を作るPresenter。 </param>
        /// <param name="viewModel"> バナーの表示先。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合。 </exception>
        public AchievementBannerCoordinator(AchievementPresenter presenter, IAchievementBannerViewModel viewModel)
        {
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        }

        /// <summary> 表示を止めている場合はtrue。 </summary>
        public bool IsSuspended => _isSuspended;

        /// <summary>
        ///     表示を止めるか、再開するかを切り替える。再開しても、<see cref="FlushAsync"/> を呼ぶまで表示しない。
        /// </summary>
        /// <param name="isSuspended"> 表示を止める場合はtrue。 </param>
        public void SetSuspended(bool isSuspended)
        {
            _isSuspended = isSuspended;
        }

        /// <summary>
        ///     表示の順番待ちへ積む。
        /// </summary>
        /// <param name="progress"> 解除した実績。 </param>
        public void Enqueue(AchievementProgressEntity progress)
        {
            _queue.Enqueue(progress);
        }

        /// <summary>
        ///     積まれたバナーを順に表示する。表示中に呼ばれた場合は、先に動いている処理が続けて表示する。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        public async ValueTask FlushAsync(CancellationToken cancellationToken)
        {
            if (_isShowing)
            {
                return;
            }

            _isShowing = true;
            try
            {
                while (!_isSuspended && _queue.Count > 0)
                {
                    // 積んだ後に言語が変わっても合うよう、文は表示する直前に作る。
                    await _viewModel.ShowAsync(_presenter.CreateBanner(_queue.Dequeue()), cancellationToken);
                }
            }
            finally
            {
                _isShowing = false;
            }
        }

        private readonly AchievementPresenter _presenter;
        private readonly IAchievementBannerViewModel _viewModel;
        private readonly Queue<AchievementProgressEntity> _queue = new();
        private bool _isSuspended = true;
        private bool _isShowing;
    }
}
