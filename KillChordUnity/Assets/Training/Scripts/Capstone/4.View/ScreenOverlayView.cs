using System;
using KillChord.Training.Capstone.Adaptor;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     戦闘画面の上に重ねる、タイトルと勝利の画面。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(ScreenOverlayView))]
    public sealed class ScreenOverlayView : MonoBehaviour
    {
        /// <summary>
        ///     表示と入力の受付を始める。
        /// </summary>
        /// <param name="viewModel"> 表示状態。 </param>
        /// <param name="signal"> 画面を切り替える操作を伝える通知。 </param>
        public void Bind(ScreenStateViewModel viewModel, IScreenTransitionSignal signal)
        {
            Unbind();
            _signal = signal ?? throw new ArgumentNullException(nameof(signal));
            _subscription = viewModel.Current.Subscribe(ShowScreen);
            _startButton.onClick.AddListener(HandleStartClicked);
            _retryButton.onClick.AddListener(HandleStartClicked);
        }

        /// <summary>
        ///     表示状態の購読と入力の受付をやめる。
        /// </summary>
        public void Unbind()
        {
            _startButton.onClick.RemoveListener(HandleStartClicked);
            _retryButton.onClick.RemoveListener(HandleStartClicked);
            _subscription?.Dispose();
            _subscription = null;
            _signal = null;
        }

        [SerializeField, Tooltip("タイトル画面のまとまり。")]
        private GameObject _titlePanel;

        [SerializeField, Tooltip("勝利の画面のまとまり。")]
        private GameObject _victoryPanel;

        [SerializeField, Tooltip("戦闘を始めるボタン。")]
        private Button _startButton;

        [SerializeField, Tooltip("もう一度遊ぶボタン。")]
        private Button _retryButton;

        private IDisposable _subscription;
        private IScreenTransitionSignal _signal;

        private void OnDestroy()
        {
            Unbind();
        }

        /// <summary>
        ///     開始またはやり直しのボタンが押されたことを処理する。
        /// </summary>
        private void HandleStartClicked()
        {
            ScreenTransitionRequestDto dto = new(ScreenKind.InGame);
            _signal.Request(in dto);
        }

        /// <summary>
        ///     表示する画面を切り替える。
        /// </summary>
        /// <param name="screen"> 表示する画面。 </param>
        private void ShowScreen(ScreenKind screen)
        {
            _titlePanel.SetActive(screen == ScreenKind.Title);
            _victoryPanel.SetActive(screen == ScreenKind.Victory);
        }
    }
}
