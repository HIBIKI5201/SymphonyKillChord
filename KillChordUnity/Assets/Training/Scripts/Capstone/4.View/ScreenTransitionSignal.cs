using KillChord.Training.Capstone.Adaptor;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     画面を切り替える操作を Adaptor 層へ伝える通知の実装。状態は持たない。
    /// </summary>
    public sealed class ScreenTransitionSignal : IScreenTransitionSignal
    {
        /// <inheritdoc />
        public event ScreenTransitionRequestHandler OnRequested;

        /// <inheritdoc />
        public void Request(in ScreenTransitionRequestDto dto)
        {
            OnRequested?.Invoke(in dto);
        }
    }
}
