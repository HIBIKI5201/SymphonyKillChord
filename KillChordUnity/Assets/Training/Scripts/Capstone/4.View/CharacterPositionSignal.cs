using KillChord.Training.Capstone.Adaptor;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     ミニオンが画面上で動いた結果の位置を Adaptor 層へ伝える通知の実装。状態は持たない。
    /// </summary>
    public sealed class CharacterPositionSignal : ICharacterPositionSignal
    {
        /// <inheritdoc />
        public event CharacterPositionHandler OnReported;

        /// <inheritdoc />
        public void Report(in CharacterPositionDto dto)
        {
            OnReported?.Invoke(in dto);
        }
    }
}
