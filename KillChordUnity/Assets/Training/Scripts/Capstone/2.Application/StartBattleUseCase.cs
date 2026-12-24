using System;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     戦闘を最初の状態から始める。
    /// </summary>
    public sealed class StartBattleUseCase
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="battle"> 戦闘の状態。 </param>
        public StartBattleUseCase(BattleEntity battle)
        {
            _battle = battle ?? throw new ArgumentNullException(nameof(battle));
        }

        /// <summary>
        ///     戦闘を始める。
        /// </summary>
        public void Execute()
        {
            _battle.Start();
        }

        private readonly BattleEntity _battle;
    }
}
