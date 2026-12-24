using System;
using KillChord.Training.Capstone.Application;

namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     戦闘の開始とやり直しを受けて、戦闘を始める処理を呼ぶ。
    /// </summary>
    public sealed class GameFlowController
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="startBattleUseCase"> 戦闘を始める処理。 </param>
        /// <param name="lifecycle"> ミニオンの表示の破棄。 </param>
        public GameFlowController(StartBattleUseCase startBattleUseCase, ICharacterLifecycle lifecycle)
        {
            _startBattleUseCase = startBattleUseCase ?? throw new ArgumentNullException(nameof(startBattleUseCase));
            _lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        }

        /// <summary>
        ///     前の戦闘の表示を片付けて、戦闘を最初から始める。
        /// </summary>
        public void StartBattle()
        {
            _lifecycle.RemoveAll();
            _startBattleUseCase.Execute();
        }

        private readonly StartBattleUseCase _startBattleUseCase;
        private readonly ICharacterLifecycle _lifecycle;
    }
}
