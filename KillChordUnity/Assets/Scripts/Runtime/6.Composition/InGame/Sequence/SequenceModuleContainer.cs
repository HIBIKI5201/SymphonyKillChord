using KillChord.Runtime.Adaptor.InGame.Sequence;
using KillChord.Runtime.Domain.InGame.Battle;

namespace KillChord.Runtime.Composition.InGame.Sequence
{
    /// <summary>
    ///     シーケンスモジュールの公開物を保持するContainerです。
    /// </summary>
    public sealed class SequenceModuleContainer
    {
        /// <summary>
        ///     Containerを生成します。
        /// </summary>
        /// <param name="battlePauseController"> ポーズ機能のControllerです。 </param>
        /// <param name="playClock"> ポーズ中とポーズ解除のカウントダウン中に止まる戦闘の時計です。 </param>
        public SequenceModuleContainer(BattlePauseController battlePauseController, PausableClock playClock)
        {
            BattlePauseController = battlePauseController;
            PlayClock = playClock;
        }

        /// <summary> インゲームシーケンス演出です。 </summary>
        public InGameSequenceDirector SequenceDirector { get; private set; }

        /// <summary> ポーズ機能のControllerです。 </summary>
        public BattlePauseController BattlePauseController { get; }

        /// <summary> ポーズ中とポーズ解除のカウントダウン中に止まる戦闘の時計です。 </summary>
        public PausableClock PlayClock { get; }

        /// <summary>
        ///     他モジュールへ公開するインゲームシーケンス演出を設定します。
        /// </summary>
        /// <param name="sequenceDirector"> 公開するインゲームシーケンス演出です。 </param>
        public void SetSequenceDirector(InGameSequenceDirector sequenceDirector)
        {
            SequenceDirector = sequenceDirector;
        }
    }
}
