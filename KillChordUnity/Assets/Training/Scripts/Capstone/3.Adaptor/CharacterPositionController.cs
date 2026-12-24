using System;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     画面上で動いたミニオンの位置を受けて、戦闘の状態へ反映する処理を呼ぶ。
    /// </summary>
    public sealed class CharacterPositionController : IDisposable
    {
        /// <summary>
        ///     必要な依存を受け取り、通知の受け取りを始める。
        /// </summary>
        /// <param name="signal"> 位置の通知。 </param>
        /// <param name="updatePositionUseCase"> 位置を反映する処理。 </param>
        public CharacterPositionController(
            ICharacterPositionSignal signal,
            UpdateCharacterPositionUseCase updatePositionUseCase)
        {
            _signal = signal ?? throw new ArgumentNullException(nameof(signal));
            _updatePositionUseCase = updatePositionUseCase
                ?? throw new ArgumentNullException(nameof(updatePositionUseCase));
            _signal.OnReported += HandleReported;
        }

        /// <summary>
        ///     通知の受け取りをやめる。
        /// </summary>
        public void Dispose()
        {
            _signal.OnReported -= HandleReported;
        }

        private readonly ICharacterPositionSignal _signal;
        private readonly UpdateCharacterPositionUseCase _updatePositionUseCase;

        /// <summary>
        ///     位置の通知を処理する。
        /// </summary>
        /// <param name="dto"> 位置の内容。 </param>
        private void HandleReported(in CharacterPositionDto dto)
        {
            _updatePositionUseCase.Execute(new CharacterId(dto.CharacterId), new PositionValue(dto.X, dto.Z));
        }
    }
}
