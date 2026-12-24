using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     カードの選択を受けて、ユニットを出す処理を呼ぶ。
    /// </summary>
    public sealed class UnitSpawnController : IDisposable
    {
        /// <summary>
        ///     必要な依存を受け取り、通知の受け取りを始める。
        /// </summary>
        /// <param name="signal"> カードの選択の通知。 </param>
        /// <param name="spawnUnitUseCase"> ユニットを出す処理。 </param>
        /// <param name="lifecycle"> ミニオンの表示の生成。 </param>
        public UnitSpawnController(
            IUnitSpawnSignal signal,
            SpawnUnitUseCase spawnUnitUseCase,
            ICharacterLifecycle lifecycle)
        {
            _signal = signal ?? throw new ArgumentNullException(nameof(signal));
            _spawnUnitUseCase = spawnUnitUseCase ?? throw new ArgumentNullException(nameof(spawnUnitUseCase));
            _lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
            _signal.OnRequested += HandleRequested;
        }

        /// <summary>
        ///     通知の受け取りをやめる。
        /// </summary>
        public void Dispose()
        {
            _signal.OnRequested -= HandleRequested;
        }

        private readonly IUnitSpawnSignal _signal;
        private readonly SpawnUnitUseCase _spawnUnitUseCase;
        private readonly ICharacterLifecycle _lifecycle;
        private readonly List<CharacterEntity> _spawnedBuffer = new();

        /// <summary>
        ///     カードの選択を処理する。
        /// </summary>
        /// <param name="dto"> 選ばれたカードの内容。 </param>
        private void HandleRequested(in UnitSpawnRequestDto dto)
        {
            _spawnedBuffer.Clear();
            if (!_spawnUnitUseCase.TryExecute(dto.UnitId, _spawnedBuffer))
            {
                return;
            }

            foreach (CharacterEntity character in _spawnedBuffer)
            {
                _lifecycle.Create(character);
            }
        }
    }
}
