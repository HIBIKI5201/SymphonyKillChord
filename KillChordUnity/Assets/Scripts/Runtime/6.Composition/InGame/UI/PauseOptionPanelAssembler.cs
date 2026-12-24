using KillChord.Runtime.Adaptor.InGame.Sequence;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Composition.Persistent.Music;
using KillChord.Runtime.View.InGame.UI;
using System;
using UnityEngine.InputSystem.UI;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     ポーズ画面のオプションボタンと、音量・判定調整の設定パネルを結びつける。
    /// </summary>
    public sealed class PauseOptionPanelAssembler : IDisposable
    {
        /// <summary>
        ///     結びつける対象を受け取る。
        /// </summary>
        /// <param name="panelView"> 設定パネルのViewです。 </param>
        /// <param name="windowView"> ポーズ画面のViewです。 </param>
        /// <param name="battlePauseController"> 戦闘ポーズの操作先です。 </param>
        /// <param name="transitionExecutor"> シーン遷移中かどうかの参照先です。 </param>
        public PauseOptionPanelAssembler(
            PauseOptionPanelView panelView,
            PauseWindowView windowView,
            BattlePauseController battlePauseController,
            PauseTransitionExecutor transitionExecutor)
        {
            _panelView = panelView;
            _windowView = windowView;
            _battlePauseController = battlePauseController;
            _transitionExecutor = transitionExecutor;
        }

        /// <summary>
        ///     設定パネルを、設定画面と同じ音量・環境設定のViewModelとCommandへ結びつける。
        /// </summary>
        /// <param name="viewModel"> ポーズ画面の文言のViewModelです。 </param>
        /// <param name="audioSettingsContainer"> 音量設定の公開コンテナです。 </param>
        /// <param name="environmentSettingsContainer"> 環境設定の公開コンテナです。 </param>
        public void Build(
            PauseWindowViewModel viewModel,
            AudioSettingsModuleContainer audioSettingsContainer,
            EnvironmentSettingsModuleContainer environmentSettingsContainer)
        {
            _panelView.Bind(
                viewModel,
                audioSettingsContainer.ViewModel,
                audioSettingsContainer.Command,
                environmentSettingsContainer.ViewModel,
                environmentSettingsContainer.Command);
            _panelView.OnClosed += HandleClosed;
            _windowView.OnOptionRequested += HandleRequested;
        }

        /// <summary>
        ///     UI取消入力を設定パネルへ結びつける。
        /// </summary>
        /// <param name="inputModule"> UI入力のモジュールです。取得できない場合はnullです。 </param>
        public void BindCancelInput(InputSystemUIInputModule inputModule)
        {
            _panelView.BindCancelInput(inputModule);
        }

        /// <summary>
        ///     開いている設定パネルを閉じる。
        /// </summary>
        public void Close()
        {
            if (_panelView != null && _panelView.IsOpen)
            {
                _panelView.Close();
            }
        }

        /// <summary>
        ///     結びつけを解除する。
        /// </summary>
        public void Dispose()
        {
            // シーンの破棄順によっては、Viewが先に破棄されている。
            if (_windowView != null)
            {
                _windowView.OnOptionRequested -= HandleRequested;
            }

            if (_panelView != null)
            {
                _panelView.OnClosed -= HandleClosed;
                _panelView.UnbindCancelInput();
                _panelView.Unbind();
            }
        }

        private readonly PauseOptionPanelView _panelView;
        private readonly PauseWindowView _windowView;
        private readonly BattlePauseController _battlePauseController;
        private readonly PauseTransitionExecutor _transitionExecutor;

        /// <summary>
        ///     オプションボタンで設定パネルを開き、閉じるまでポーズ操作による解除を止める。
        /// </summary>
        private void HandleRequested()
        {
            if (_transitionExecutor.IsTransitioning || !_battlePauseController.IsPaused)
            {
                return;
            }

            _battlePauseController.SetResumeLocked(true);
            _windowView.SetInteractionEnabled(false);
            _panelView.Open();
        }

        /// <summary>
        ///     設定パネルを閉じた後に、ポーズ画面の操作へ戻す。
        /// </summary>
        private void HandleClosed()
        {
            _battlePauseController.SetResumeLocked(false);
            if (_battlePauseController.IsPaused && !_battlePauseController.IsResumeCountingDown && !_transitionExecutor.IsTransitioning)
            {
                _windowView.SetInteractionEnabled(true);
                _windowView.SelectOptionButton();
            }
        }
    }
}
