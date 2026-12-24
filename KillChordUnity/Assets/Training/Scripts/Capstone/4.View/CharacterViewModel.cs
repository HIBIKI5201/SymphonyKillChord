using System;
using KillChord.Training.Capstone.Adaptor;
using R3;
using UnityEngine;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     ミニオン1体の表示状態を持つ。
    /// </summary>
    public sealed class CharacterViewModel : ICharacterViewModel, IDisposable
    {
        /// <summary> 移動先。 </summary>
        public ReadOnlyReactiveProperty<Vector3> Destination => _destination;

        /// <summary> 移動速度。 </summary>
        public ReadOnlyReactiveProperty<float> MoveSpeed => _moveSpeed;

        /// <summary> 移動中か。 </summary>
        public ReadOnlyReactiveProperty<bool> IsMoving => _isMoving;

        /// <inheritdoc />
        public void Apply(in CharacterViewDto dto)
        {
            _moveSpeed.Value = dto.MoveSpeed;
            _isMoving.Value = dto.IsMoving;
            _destination.Value = new Vector3(dto.DestinationX, 0f, dto.DestinationZ);
        }

        /// <summary>
        ///     表示状態を破棄する。
        /// </summary>
        public void Dispose()
        {
            _destination.Dispose();
            _moveSpeed.Dispose();
            _isMoving.Dispose();
        }

        private readonly ReactiveProperty<Vector3> _destination = new(Vector3.zero);
        private readonly ReactiveProperty<float> _moveSpeed = new(0f);
        private readonly ReactiveProperty<bool> _isMoving = new(false);
    }
}
