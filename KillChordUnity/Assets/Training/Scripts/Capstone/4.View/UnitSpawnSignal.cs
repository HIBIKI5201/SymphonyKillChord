using KillChord.Training.Capstone.Adaptor;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     カードが選ばれたことを Adaptor 層へ伝える通知の実装。状態は持たない。
    /// </summary>
    public sealed class UnitSpawnSignal : IUnitSpawnSignal
    {
        /// <inheritdoc />
        public event UnitSpawnRequestHandler OnRequested;

        /// <inheritdoc />
        public void Request(in UnitSpawnRequestDto dto)
        {
            OnRequested?.Invoke(in dto);
        }
    }
}
