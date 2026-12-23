using System;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     画面上で動いたミニオンの位置を、戦闘の状態に反映する。
    /// </summary>
    public sealed class UpdateCharacterPositionUseCase
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="battle"> 戦闘の状態。 </param>
        public UpdateCharacterPositionUseCase(BattleEntity battle)
        {
            _battle = battle ?? throw new ArgumentNullException(nameof(battle));
        }

        /// <summary>
        ///     位置を反映する。戦場にいないミニオンは無視する。
        /// </summary>
        /// <param name="id"> ミニオンの識別子。 </param>
        /// <param name="position"> 新しい位置。 </param>
        public void Execute(CharacterId id, PositionValue position)
        {
            if (_battle.TryGetCharacter(id, out CharacterEntity character))
            {
                character.RecordPosition(position);
            }
        }

        private readonly BattleEntity _battle;
    }
}
