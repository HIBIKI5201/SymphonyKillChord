using System;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     ミニオン1体の状態を DTO に変換し、ViewModel へ渡す。
    /// </summary>
    public sealed class CharacterPresenter
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="character"> 表示するミニオン。 </param>
        /// <param name="viewModel"> 反映先の ViewModel。 </param>
        public CharacterPresenter(CharacterEntity character, ICharacterViewModel viewModel)
        {
            _character = character ?? throw new ArgumentNullException(nameof(character));
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        }

        /// <summary>
        ///     現在の状態を ViewModel へ渡す。
        /// </summary>
        public void Present()
        {
            CharacterViewDto dto = new(
                _character.Destination.X,
                _character.Destination.Z,
                _character.MoveSpeed.Value,
                _character.IsMoving);
            _viewModel.Apply(in dto);
        }

        private readonly CharacterEntity _character;
        private readonly ICharacterViewModel _viewModel;
    }
}
