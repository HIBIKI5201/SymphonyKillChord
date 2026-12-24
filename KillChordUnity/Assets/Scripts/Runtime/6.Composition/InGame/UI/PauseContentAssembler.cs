using KillChord.Runtime.Adaptor.InGame.UI;
using KillChord.Runtime.Adaptor.Persistent.Localization;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.View.InGame.UI;
using System;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     ポーズ画面の文言とミッション欄を組み立てる。
    /// </summary>
    public sealed class PauseContentAssembler : IDisposable
    {
        /// <summary>
        ///     表示先を受け取る。
        /// </summary>
        /// <param name="windowView"> ポーズ画面のViewです。 </param>
        /// <param name="missionPanelView"> ミッションの達成状況を出すViewです。無い場合はnullです。 </param>
        public PauseContentAssembler(PauseWindowView windowView, PauseMissionPanelView missionPanelView)
        {
            _windowView = windowView;
            _missionPanelView = missionPanelView;
        }

        /// <summary> ポーズ画面の文言のViewModelです。 </summary>
        public PauseWindowViewModel ViewModel { get; private set; }

        /// <summary>
        ///     文言とミッション欄のViewModelを作り、Viewへ結びつける。
        /// </summary>
        /// <param name="textProvider"> 文言の取得元です。 </param>
        /// <param name="missionRuntimeService"> ミッションの状態です。無い場合はnullです。 </param>
        public void Build(IUiTextProvider textProvider, MissionRuntimeService missionRuntimeService)
        {
            ViewModel = new PauseWindowViewModel();
            _presenter = new PauseWindowPresenter(ViewModel, textProvider, missionRuntimeService);
            _windowView.Bind(ViewModel);
            if (_missionPanelView != null)
            {
                _missionPanelView.Bind(ViewModel);
            }
        }

        /// <summary>
        ///     ポーズを開くたびに、最新の言語と達成状況で表示を作り直す。
        /// </summary>
        public void Present()
        {
            _presenter.Present();
        }

        /// <summary>
        ///     結びつけを解除する。
        /// </summary>
        public void Dispose()
        {
            // シーンの破棄順によっては、Viewが先に破棄されている。
            if (_windowView != null)
            {
                _windowView.Unbind();
            }

            if (_missionPanelView != null)
            {
                _missionPanelView.Unbind();
            }

            ViewModel?.Dispose();
            ViewModel = null;
            _presenter = null;
        }

        private readonly PauseWindowView _windowView;
        private readonly PauseMissionPanelView _missionPanelView;
        private PauseWindowPresenter _presenter;
    }
}
